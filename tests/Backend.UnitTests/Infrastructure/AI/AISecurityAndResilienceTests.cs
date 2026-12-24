using RepairShop.Application.Modules.AIAdvisory.Services;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.AIAdvisory.DTOs;
using RepairShop.Application.Modules.Appointments.Contracts;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Customers.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Warranty.Contracts;
using RepairShop.Application.Modules.Warranty.Queries;
using RepairShop.Domain.Common;
using RepairShop.Infrastructure.Modules.AIAdvisory;
using Xunit;

namespace RepairShop.UnitTests.Infrastructure.AI;

public class AISecurityAndResilienceTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage _response;
        public StubHttpMessageHandler(HttpResponseMessage response) => _response = response;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_response);
    }

    private static readonly DateOnly Today = new(2026, 11, 9);

    private static AIConsultationClient CreateClient(
        HttpResponseMessage response,
        IWarrantyReadContract? warrantyRead = null,
        ITicketTrackingReadContract? ticketTrackingRead = null,
        ICustomerLookupContract? customerRepo = null)
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(response))
        {
            BaseAddress = new Uri("http://localhost:8000")
        };

        var catalog = new Mock<IServiceCatalogQueryService>();
        catalog.Setup(c => c.GetAvailableServicesAsync(It.IsAny<string>())).ReturnsAsync([]);
        catalog.Setup(c => c.GetAvailablePartsAsync(It.IsAny<string?>())).ReturnsAsync([]);

        var appointmentRead = new Mock<IAppointmentReadContract>();
        appointmentRead.Setup(r => r.ListTimeSlotsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        appointmentRead.Setup(r => r.CountBookedBatchAsync(
                It.IsAny<IReadOnlyCollection<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var clock = new Mock<IBusinessClock>();
        clock.SetupGet(c => c.Now)
            .Returns(new DateTimeOffset(2026, 11, 9, 8, 0, 0, TimeSpan.FromHours(7)));

        return new AIConsultationClient(
            httpClient,
            catalog.Object,
            appointmentRead.Object,
            clock.Object,
            NullLogger<AIConsultationClient>.Instance,
            null,
            warrantyRead,
            ticketTrackingRead,
            customerRepo);
    }

    [Fact]
    public async Task GetConsultationAsync_WarrantyAndTracking_StripsHallucinatedIdsAndUsesContextValues()
    {
        var pkgId = Guid.NewGuid();
        var warrantyRead = new Mock<IWarrantyReadContract>();
        warrantyRead.Setup(r => r.GetActivePackagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new WarrantyPackageSummaryDto(pkgId, "Gói chuẩn 6T", "Mô tả chuẩn", 6, "Bảo hành lỗi kỹ thuật 6 tháng", true)]);
        warrantyRead.Setup(r => r.GetByWarrantyCodeForPublicAsync("BH-20261109-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PublicWarrantyInfoDto(
                "BH-20261109-001", "RS-20261109-001", "iPhone 13",
                new DateOnly(2026, 9, 1), new DateOnly(2027, 3, 1),
                "Không áp dụng rơi vỡ", "Active", false, "Gói chuẩn 6T"));

        var ticketRepo = new Mock<ITicketTrackingReadContract>();
        ticketRepo.Setup(r => r.GetTrackingByCodeAsync("RS-20261109-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TicketTrackingSummaryDto(
                Guid.NewGuid(), "RS-20261109-001", Guid.NewGuid(), "iPhone 13",
                RepairStatusCodes.Diagnosing, "Đang kiểm tra",
                [
                    new TicketTrackingHistoryItemDto(RepairStatusCodes.Assigned, "Đã phân công", DateTime.UtcNow.AddMinutes(-10)),
                    new TicketTrackingHistoryItemDto(RepairStatusCodes.Diagnosing, "Đang kiểm tra", DateTime.UtcNow)
                ]));

        var aiBody = new
        {
            status = "SUCCESS",
            intent = "WARRANTY",
            executedAgents = new[] { "WARRANTY", "TRACKING" },
            warranty = new
            {
                policies = new[]
                {
                    new { packageId = "pkg-fake-999", name = "Bịa 10 năm", durationMonths = 120, terms = "Free all", description = "Fake" },
                    new { packageId = pkgId.ToString(), name = "Tên AI bịa", durationMonths = 999, terms = "Miễn phí 100%", description = "Tampered" }
                },
                warranties = new[]
                {
                    new { warrantyCode = "BH-FAKE-999", ticketCode = "RS-FAKE", deviceLabel = "Fake", status = "Active", startDate = "2020-01-01", endDate = "2030-01-01", isExpired = false },
                    new { warrantyCode = "BH-20261109-001", ticketCode = "TAMPERED", deviceLabel = "TAMPERED", status = "Active", startDate = "2000-01-01", endDate = "2099-01-01", isExpired = false }
                },
                missingInformation = Array.Empty<string>(),
                requiresVerification = false,
                explanation = "Phiếu BH-20261109-001 còn hạn."
            },
            tracking = new
            {
                tickets = new[]
                {
                    new { ticketCode = "RS-FAKE-999", deviceLabel = "Fake", status = "Delivered", statusLabel = "Fake", statusHistory = Array.Empty<object>() },
                    new { ticketCode = "RS-20261109-001", deviceLabel = "TAMPERED", status = "Delivered", statusLabel = "AI bịa đã giao", statusHistory = Array.Empty<object>() }
                },
                missingInformation = Array.Empty<string>(),
                explanation = "Đơn đang sửa."
            },
            reason = "Đã tra cứu.",
            disclaimer = "Tham khảo."
        };

        var client = CreateClient(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(aiBody) },
            warrantyRead.Object, ticketRepo.Object);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Kiểm tra BH-20261109-001 và RS-20261109-001",
            Today.AddDays(1), AllowWarranty: true, AllowTracking: true,
            TicketCode: "RS-20261109-001", WarrantyCode: "BH-20261109-001"));

        Assert.True(result.AiAvailable);
        Assert.Equal("SUCCESS", result.Status);

        Assert.NotNull(result.Warranty);
        Assert.Single(result.Warranty!.Policies);
        Assert.Equal("Gói chuẩn 6T", result.Warranty.Policies[0].Name);
        Assert.Equal(6, result.Warranty.Policies[0].DurationMonths);
        Assert.Single(result.Warranty.Warranties);
        Assert.Equal("BH-20261109-001", result.Warranty.Warranties[0].WarrantyCode);
        Assert.Equal("iPhone 13", result.Warranty.Warranties[0].DeviceLabel);
        Assert.Equal("2027-03-01", result.Warranty.Warranties[0].EndDate);
        Assert.True(result.Warranty.RequiresVerification);

        Assert.NotNull(result.Tracking);
        Assert.Single(result.Tracking!.Tickets);
        Assert.Equal("RS-20261109-001", result.Tracking.Tickets[0].TicketCode);
        Assert.Equal(RepairStatusCodes.Diagnosing, result.Tracking.Tickets[0].Status);
        Assert.Equal("Đang kiểm tra", result.Tracking.Tickets[0].StatusLabel);
        Assert.Equal(2, result.Tracking.Tickets[0].StatusHistory.Count);
    }

    [Fact]
    public async Task GetConsultationAsync_WhenAllWarrantyAndTrackingHallucinated_ReturnsNoMatch()
    {
        var aiBody = new
        {
            status = "SUCCESS",
            intent = "WARRANTY",
            executedAgents = new[] { "WARRANTY" },
            warranty = new
            {
                policies = Array.Empty<object>(),
                warranties = new[]
                {
                    new { warrantyCode = "BH-FAKE-000", ticketCode = "RS-FAKE", deviceLabel = "iPhone", status = "Active", startDate = "2026-01-01", endDate = "2027-01-01", isExpired = false }
                },
                missingInformation = Array.Empty<string>(),
                requiresVerification = true,
                explanation = "Dữ liệu giả."
            },
            reason = "Fake warranty",
            disclaimer = "Tham khảo."
        };

        var client = CreateClient(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(aiBody) });

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Kiểm tra bảo hành BH-FAKE-000",
            AllowWarranty: true, AllowTracking: true));

        Assert.True(result.AiAvailable);
        Assert.Equal("NO_MATCH", result.Status);
        Assert.NotNull(result.Warranty);
        Assert.Empty(result.Warranty!.Warranties);
    }

    [Fact]
    public async Task GetConsultationAsync_GuestWithoutExplicitCode_NeverQueriesCustomerHistory()
    {
        var customerRepo = new Mock<ICustomerLookupContract>();
        var warrantyRead = new Mock<IWarrantyReadContract>();
        var ticketRepo = new Mock<ITicketTrackingReadContract>();
        warrantyRead.Setup(r => r.GetActivePackagesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var aiBody = new
        {
            status = "NEED_CLARIFICATION",
            intent = "TRACKING",
            executedAgents = new[] { "TRACKING" },
            tracking = new
            {
                tickets = Array.Empty<object>(),
                missingInformation = new[] { "ticketCode" },
                explanation = "Vui lòng nhập mã phiếu."
            },
            missingInformation = new[] { "ticketCode" },
            reason = "Vui lòng nhập mã phiếu.",
            disclaimer = "Tham khảo."
        };

        var client = CreateClient(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(aiBody) },
            warrantyRead.Object, ticketRepo.Object, customerRepo.Object);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "iPhone", "13", "Máy tôi sửa xong chưa",
            ActorType: "GUEST", Phone: "0901234567", UserId: Guid.NewGuid(),
            AllowWarranty: true, AllowTracking: true));

        Assert.Equal("NEED_CLARIFICATION", result.Status);
        customerRepo.Verify(r => r.GetByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        warrantyRead.Verify(r => r.GetByCustomerIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        ticketRepo.Verify(r => r.GetTrackingByCustomerIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetConsultationAsync_CustomerWithUserId_LoadsCustomerWarrantyAndTrackingContext()
    {
        var userId = Guid.NewGuid();
        var customer = new CustomerSummaryDto(Guid.NewGuid(), userId, "Nguyễn Văn A", "0901234567", null, null);

        var customerRepo = new Mock<ICustomerLookupContract>();
        customerRepo.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);

        var warrantyRead = new Mock<IWarrantyReadContract>();
        warrantyRead.Setup(r => r.GetActivePackagesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        warrantyRead.Setup(r => r.GetByCustomerIdAsync(customer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new WarrantySummaryDto("BH-CUS-01", Guid.NewGuid(), "RS-CUS-01", "Samsung Galaxy S24", new DateOnly(2026, 10, 1), new DateOnly(2027, 4, 1), "Active", false)]);

        var ticketRepo = new Mock<ITicketTrackingReadContract>();
        ticketRepo.Setup(r => r.GetTrackingByCustomerIdAsync(customer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new TicketTrackingSummaryDto(
                Guid.NewGuid(), "RS-CUS-01", Guid.NewGuid(), "Samsung Galaxy S24",
                RepairStatusCodes.Diagnosing, "Đang kiểm tra",
                [
                    new TicketTrackingHistoryItemDto(RepairStatusCodes.Assigned, "Đã phân công", DateTime.UtcNow.AddMinutes(-10)),
                    new TicketTrackingHistoryItemDto(RepairStatusCodes.Diagnosing, "Đang kiểm tra", DateTime.UtcNow)
                ])]);

        var aiBody = new
        {
            status = "SUCCESS",
            intent = "TRACKING",
            executedAgents = new[] { "TRACKING" },
            tracking = new
            {
                tickets = new[]
                {
                    new { ticketCode = "RS-CUS-01", deviceLabel = "Samsung Galaxy S24", status = "DIAGNOSING", statusLabel = "Đang kiểm tra", statusHistory = Array.Empty<object>() }
                },
                missingInformation = Array.Empty<string>(),
                explanation = "Phiếu RS-CUS-01 đang kiểm tra."
            },
            reason = "Phiếu RS-CUS-01 đang kiểm tra.",
            disclaimer = "Tham khảo."
        };

        var client = CreateClient(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(aiBody) },
            warrantyRead.Object, ticketRepo.Object, customerRepo.Object);

        var result = await client.GetConsultationAsync(new ConsultationRequest(
            "Phone", "Samsung", "Galaxy S24", "Tiến độ sửa máy của tôi",
            ActorType: "CUSTOMER", UserId: userId,
            AllowWarranty: true, AllowTracking: true));

        Assert.Equal("SUCCESS", result.Status);
        customerRepo.Verify(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        warrantyRead.Verify(r => r.GetByCustomerIdAsync(customer.Id, It.IsAny<CancellationToken>()), Times.Once);
        ticketRepo.Verify(r => r.GetTrackingByCustomerIdAsync(customer.Id, It.IsAny<CancellationToken>()), Times.Once);
        Assert.NotNull(result.Tracking);
        Assert.Equal("RS-CUS-01", result.Tracking!.Tickets.Single().TicketCode);
    }

    [Fact]
    public async Task TrackWarrantyByCodeQueryHandler_HandlesActiveVoidedAndNotFound()
    {
        var futureStart = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));
        var futureEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(170));

        var warrantyRead = new Mock<IWarrantyReadContract>();
        warrantyRead.Setup(r => r.GetByWarrantyCodeForPublicAsync("BH-ACT-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PublicWarrantyInfoDto("BH-ACT-1", "RS-1", "iPhone 13", futureStart, futureEnd, "6 tháng", "Active", false, "Tiêu chuẩn"));
        warrantyRead.Setup(r => r.GetByWarrantyCodeForPublicAsync("BH-VOID-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PublicWarrantyInfoDto("BH-VOID-1", "RS-2", "Dell XPS", futureStart, futureEnd, "6 tháng", "Voided", false, null));
        warrantyRead.Setup(r => r.GetByWarrantyCodeForPublicAsync("BH-NONE", It.IsAny<CancellationToken>()))
            .ReturnsAsync((PublicWarrantyInfoDto?)null);

        var handler = new TrackWarrantyByCodeQueryHandler(warrantyRead.Object);

        var resActive = await handler.Handle(new TrackWarrantyByCodeQuery("BH-ACT-1"), CancellationToken.None);
        Assert.Equal("Active", resActive.Status);
        Assert.False(resActive.IsExpired);
        Assert.Equal("Tiêu chuẩn", resActive.PackageName);

        var resVoided = await handler.Handle(new TrackWarrantyByCodeQuery("BH-VOID-1"), CancellationToken.None);
        Assert.Equal("Voided", resVoided.Status);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new TrackWarrantyByCodeQuery("BH-NONE"), CancellationToken.None));
    }
}
