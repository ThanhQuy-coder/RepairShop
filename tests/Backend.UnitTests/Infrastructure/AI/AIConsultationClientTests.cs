using RepairShop.Application.Modules.AIAdvisory.Services;
using System.Net;
using System.Net.Http.Json;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.AIAdvisory.DTOs;
using RepairShop.Application.Modules.Appointments.Contracts;
using RepairShop.Infrastructure.Modules.AIAdvisory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace RepairShop.UnitTests.Infrastructure.AI;

public class AIConsultationClientTests
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 10);

    private static AIConsultationClient CreateClient(
        HttpResponseMessage response,
        List<CatalogServiceItem>? services = null,
        List<CatalogPartItem>? parts = null,
        List<TimeSlotSummaryDto>? slots = null,
        int booked = 0,
        IAICircuitBreaker? circuitBreaker = null)
    {
        var httpClient = new HttpClient(new FakeHttpMessageHandler(response))
        {
            BaseAddress = new Uri("http://localhost:8000")
        };

        var catalog = new Mock<IServiceCatalogQueryService>();
        catalog.Setup(c => c.GetAvailableServicesAsync(It.IsAny<string>()))
            .ReturnsAsync(services ?? []);
        catalog.Setup(c => c.GetAvailablePartsAsync(It.IsAny<string?>()))
            .ReturnsAsync(parts ?? []);

        var appointmentRead = new Mock<IAppointmentReadContract>();
        appointmentRead.Setup(r => r.ListTimeSlotsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(slots ?? []);
        appointmentRead
            .Setup(r => r.CountBookedBatchAsync(
                It.IsAny<IReadOnlyCollection<DateOnly>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<DateOnly> dates, CancellationToken _) =>
                booked == 0 || slots is null
                    ? new Dictionary<(DateOnly, Guid), int>()
                    : dates.SelectMany(d => slots.Select(s => ((d, s.Id), booked)))
                        .ToDictionary(x => x.Item1, x => x.booked));

        var clock = new Mock<IBusinessClock>();
        clock.SetupGet(c => c.Now)
            .Returns(new DateTimeOffset(2026, 11, 9, 8, 0, 0, TimeSpan.FromHours(7)));

        return new AIConsultationClient(
            httpClient,
            catalog.Object,
            appointmentRead.Object,
            clock.Object,
            NullLogger<AIConsultationClient>.Instance,
            circuitBreaker);
    }

    private static TimeSlotSummaryDto CreateSlot()
        => new(Guid.NewGuid(), null, new TimeOnly(9, 0), new TimeOnly(10, 0), MaxCapacity: 3, IsActive: true);

    private static object SuccessBody(TimeSlotSummaryDto slot, string? serviceId = "svc-1", Guid? requestId = null)
    {
        return new
        {
            requestId,
            status = "SUCCESS",
            intent = "DIAGNOSIS",
            executedAgents = new[] { "DIAGNOSIS", "QUOTATION", "APPOINTMENT" },
            diagnosis = new
            {
                possibleCauses = new[] { new { name = "Pin chai", confidence = "HIGH" } },
                suggestedServices = new[]
                {
                    new { serviceId, serviceName = "TÊN DO AI BỊA", confidence = "HIGH" }
                },
                suggestedParts = new[]
                {
                    new { partId = "part-1", partName = "TÊN DO AI BỊA", confidence = "MEDIUM" }
                },
                missingInformation = Array.Empty<string>(),
                explanation = "Pin có thể đã chai."
            },
            quotation = new
            {
                items = new[]
                {
                    new
                    {
                        itemId = serviceId, itemType = "SERVICE", name = "TÊN DO AI BỊA",
                        quantity = 1, unitPrice = 999_999m, lineTotal = 999_999m
                    }
                },
                estimatedTotal = 999_999m,
                currency = "VND",
                assumptions = Array.Empty<string>(),
                explanation = "Giá tham khảo."
            },
            appointment = new
            {
                suggestedSlots = new[]
                {
                    new
                    {
                        timeSlotId = slot.Id.ToString(), slotStart = "09:00", slotEnd = "10:00",
                        available = 3, isFull = false, appointmentDate = "2026-11-10"
                    }
                },
                bookingDraft = new
                {
                    fullName = (string?)null, phone = (string?)null,
                    appointmentDate = "2026-11-10", timeSlotId = slot.Id.ToString(),
                    deviceType = "phone", brand = "iPhone", model = "13",
                    issueDescription = "Pin tụt nhanh"
                },
                missingInformation = new[] { "fullName", "phone" },
                requiresUserConfirmation = true,
                explanation = "Còn chỗ."
            },
            reason = "Đã tư vấn.",
            disclaimer = "Tham khảo."
        };
    }

    [Fact]
    public async Task GetConsultationAsync_UsesCatalogNamesAndPrices_NotAiText()
    {
        var slot = CreateSlot();
        var services = new List<CatalogServiceItem>
        {
            new("svc-1", "Thay pin", "Phone", 400_000m)
        };
        var parts = new List<CatalogPartItem>
        {
            new("part-1", "Pin iPhone 13", 350_000m, "Phone", true, 10)
        };
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(SuccessBody(slot))
        };
        var client = CreateClient(response, services, parts, [slot]);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Pin tụt nhanh", Tomorrow));

        Assert.True(result.AiAvailable);
        Assert.Equal("SUCCESS", result.Status);
        Assert.NotNull(result.Diagnosis);
        Assert.Equal("Thay pin", result.Diagnosis!.SuggestedServices.Single().ServiceName);
        Assert.Equal("Pin iPhone 13", result.Diagnosis.SuggestedParts.Single().PartName);

        Assert.NotNull(result.Quotation);
        Assert.Equal(400_000m, result.Quotation!.Items.Single().UnitPrice);
        Assert.Equal(400_000m, result.Quotation.EstimatedTotal);

        Assert.NotNull(result.Appointment);
        Assert.Equal(slot.Id.ToString(), result.Appointment!.SuggestedSlots.Single().TimeSlotId);
        Assert.Equal(Tomorrow, result.Appointment.BookingDraft!.AppointmentDate);
        Assert.True(result.Appointment.RequiresUserConfirmation);
    }

    [Fact]
    public async Task GetConsultationAsync_DropsUnknownIdsAndInvalidSlot()
    {
        var slot = CreateSlot();
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(SuccessBody(slot, serviceId: "svc-fake"))
        };
        var client = CreateClient(response, [], [], [slot]);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Pin tụt nhanh", Tomorrow));

        Assert.NotNull(result.Diagnosis);
        Assert.Empty(result.Diagnosis!.SuggestedServices);
        Assert.Empty(result.Diagnosis.SuggestedParts); // part-1 không có trong catalog
        Assert.NotNull(result.Quotation);
        Assert.Empty(result.Quotation!.Items);
        Assert.NotNull(result.Appointment);
        Assert.Equal(slot.Id.ToString(), result.Appointment!.SuggestedSlots.Single().TimeSlotId);
    }

    [Fact]
    public async Task GetConsultationAsync_WhenAiFails_ReturnsUnavailable()
    {
        var response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        var client = CreateClient(response, [new("svc-1", "Thay pin", "Phone", 100m)]);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Pin tụt nhanh", Tomorrow));

        Assert.False(result.AiAvailable);
        Assert.Equal("ERROR", result.Status);
        Assert.Contains("không khả dụng", result.Message);
    }

    [Fact]
    public async Task GetConsultationAsync_PastRequestedDate_DoesNotCallAi()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(SuccessBody(CreateSlot()))
        };
        var client = CreateClient(response);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Pin tụt nhanh", new DateOnly(2026, 11, 1)));

        Assert.Equal("NO_MATCH", result.Status);
        Assert.Contains("đã qua", result.Message);
    }

    [Fact]
    public async Task GetConsultationAsync_MapsOutOfScope()
    {
        var body = new
        {
            status = "OUT_OF_SCOPE",
            intent = "UNKNOWN",
            executedAgents = Array.Empty<string>(),
            reason = "Ngoài phạm vi.",
            disclaimer = "Tham khảo."
        };
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(body)
        };
        var client = CreateClient(response);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Viết bài thơ", Tomorrow));

        Assert.True(result.AiAvailable);
        Assert.Equal("OUT_OF_SCOPE", result.Status);
    }

    [Fact]
    public async Task GetConsultationAsync_WhenRequestIdMismatches_ReturnsUnavailable()
    {
        var slot = CreateSlot();
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(SuccessBody(slot, requestId: Guid.NewGuid()))
        };
        var client = CreateClient(response, [new("svc-1", "Thay pin", "Phone", 400_000m)], [], [slot]);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Pin tụt nhanh", Tomorrow));

        Assert.False(result.AiAvailable);
        Assert.Equal("ERROR", result.Status);
    }

    [Fact]
    public async Task GetConsultationAsync_SanitizesPriceAndCertaintyInExplanation()
    {
        var slot = CreateSlot();
        var body = new
        {
            status = "SUCCESS",
            intent = "DIAGNOSIS",
            executedAgents = new[] { "DIAGNOSIS" },
            diagnosis = new
            {
                possibleCauses = new[] { new { name = "Chắc chắn hỏng pin giá 500k", confidence = "HIGH" } },
                suggestedServices = new[] { new { serviceId = "svc-1", confidence = "HIGH" } },
                suggestedParts = Array.Empty<object>(),
                missingInformation = Array.Empty<string>(),
                explanation = "Máy chắc chắn 100% hỏng pin, chi phí thay là 999.000đ."
            },
            reason = "Đã tư vấn chắc chắn.",
            disclaimer = "Tham khảo."
        };
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(body)
        };
        var client = CreateClient(response, [new("svc-1", "Thay pin", "Phone", 400_000m)], [], [slot]);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Pin tụt nhanh", Tomorrow));

        Assert.True(result.AiAvailable);
        Assert.NotNull(result.Diagnosis);
        Assert.DoesNotContain("999.000", result.Diagnosis!.Explanation);
        Assert.DoesNotContain("100%", result.Diagnosis.Explanation);
        Assert.DoesNotContain("500k", result.Diagnosis.PossibleCauses.Single().Name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("chắc chắn", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetConsultationAsync_WhenCircuitBreakerOpen_SkipsHttpCall()
    {
        var breaker = new Mock<IAICircuitBreaker>();
        breaker.Setup(b => b.CanExecute()).Returns(false);

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(SuccessBody(CreateSlot()))
        };
        var client = CreateClient(response, circuitBreaker: breaker.Object);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Pin tụt nhanh", Tomorrow));

        Assert.False(result.AiAvailable);
        Assert.Equal("ERROR", result.Status);
    }
}
