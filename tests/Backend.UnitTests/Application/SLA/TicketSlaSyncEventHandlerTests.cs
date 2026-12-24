using Moq;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Devices.Contracts.DTOs;
using RepairShop.Application.Modules.SLA.EventHandlers;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts.Events;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.SLA.Entities;
using RepairShop.Domain.Modules.SLA.Enums;

namespace RepairShop.UnitTests.Application.SLA;

public sealed class TicketSlaSyncEventHandlerTests
{
    [Fact]
    public async Task TicketCreated_WhenPolicyMatches_CreatesTicketSla()
    {
        var ticketId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var receivedAt = new DateTime(2026, 12, 24, 8, 0, 0, DateTimeKind.Utc);
        var policy = new SLAPolicy("CHECKED_IN", DeviceType.Phone, 120);

        var deviceLookup = new Mock<IDeviceLookupContract>();
        deviceLookup.Setup(d => d.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeviceSummaryDto(deviceId, Guid.NewGuid(), null, DeviceType.Phone, "Apple", "iPhone 15", null));

        var policyRepo = new Mock<ISlaPolicyRepository>();
        policyRepo.Setup(p => p.FindBestMatchingActiveAsync("CHECKED_IN", DeviceType.Phone, It.IsAny<CancellationToken>()))
            .ReturnsAsync(policy);

        TicketSLA? added = null;
        var slaRepo = new Mock<ITicketSlaRepository>();
        slaRepo.Setup(r => r.AddAsync(It.IsAny<TicketSLA>(), It.IsAny<CancellationToken>()))
            .Callback<TicketSLA, CancellationToken>((s, _) => added = s)
            .Returns(Task.CompletedTask);

        var handler = new TicketSlaSyncEventHandler(deviceLookup.Object, policyRepo.Object, slaRepo.Object);
        await handler.Handle(new TicketCreatedIntegrationEvent(ticketId, deviceId, "CHECKED_IN", receivedAt), CancellationToken.None);

        Assert.NotNull(added);
        Assert.Equal(ticketId, added!.RepairTicketId);
        Assert.Equal(policy.Id, added.SLAPolicyId);
        Assert.Equal("CHECKED_IN", added.StatusCode);
        Assert.Equal(receivedAt, added.StartedAt);
        Assert.Equal(receivedAt.AddMinutes(120), added.DueAt);
        Assert.Equal(SLAStatus.OnTrack, added.Status);
        slaRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TicketStatusChanged_WhenPolicyMatches_CompletesOldAndCreatesNewSla()
    {
        var ticketId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var changedAt = new DateTime(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
        var oldSla = new TicketSLA(ticketId, Guid.NewGuid(), "CHECKED_IN", changedAt.AddMinutes(-30), 60);
        var nextPolicy = new SLAPolicy("DIAGNOSING", null, 240);

        var deviceLookup = new Mock<IDeviceLookupContract>();
        deviceLookup.Setup(d => d.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeviceSummaryDto(deviceId, Guid.NewGuid(), null, DeviceType.Laptop, "Dell", "XPS 13", null));

        var policyRepo = new Mock<ISlaPolicyRepository>();
        policyRepo.Setup(p => p.FindBestMatchingActiveAsync("DIAGNOSING", DeviceType.Laptop, It.IsAny<CancellationToken>()))
            .ReturnsAsync(nextPolicy);

        TicketSLA? added = null;
        var slaRepo = new Mock<ITicketSlaRepository>();
        slaRepo.Setup(r => r.GetActiveByTicketIdAsync(ticketId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([oldSla]);
        slaRepo.Setup(r => r.AddAsync(It.IsAny<TicketSLA>(), It.IsAny<CancellationToken>()))
            .Callback<TicketSLA, CancellationToken>((s, _) => added = s)
            .Returns(Task.CompletedTask);

        var handler = new TicketSlaSyncEventHandler(deviceLookup.Object, policyRepo.Object, slaRepo.Object);
        await handler.Handle(
            new TicketStatusChangedIntegrationEvent(ticketId, deviceId, "CHECKED_IN", "DIAGNOSING", changedAt),
            CancellationToken.None);

        Assert.Equal(SLAStatus.Completed, oldSla.Status);
        Assert.Equal(changedAt, oldSla.CompletedAt);
        Assert.NotNull(added);
        Assert.Equal(nextPolicy.Id, added!.SLAPolicyId);
        Assert.Equal("DIAGNOSING", added.StatusCode);
        Assert.Equal(changedAt.AddMinutes(240), added.DueAt);
        slaRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TicketStatusChanged_WhenNoPolicyMatches_CompletesOldWithoutCreatingNewSla()
    {
        var ticketId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var changedAt = new DateTime(2026, 12, 24, 15, 0, 0, DateTimeKind.Utc);
        var oldSla = new TicketSLA(ticketId, Guid.NewGuid(), "READY_FOR_PICKUP", changedAt.AddMinutes(-15), 30);

        var deviceLookup = new Mock<IDeviceLookupContract>();
        deviceLookup.Setup(d => d.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeviceSummaryDto(deviceId, Guid.NewGuid(), null, DeviceType.Phone, "Samsung", "S24", null));

        var policyRepo = new Mock<ISlaPolicyRepository>();
        policyRepo.Setup(p => p.FindBestMatchingActiveAsync("DELIVERED", DeviceType.Phone, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SLAPolicy?)null);

        var slaRepo = new Mock<ITicketSlaRepository>();
        slaRepo.Setup(r => r.GetActiveByTicketIdAsync(ticketId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([oldSla]);

        var handler = new TicketSlaSyncEventHandler(deviceLookup.Object, policyRepo.Object, slaRepo.Object);
        await handler.Handle(
            new TicketStatusChangedIntegrationEvent(ticketId, deviceId, "READY_FOR_PICKUP", "DELIVERED", changedAt),
            CancellationToken.None);

        Assert.Equal(SLAStatus.Completed, oldSla.Status);
        Assert.Equal(changedAt, oldSla.CompletedAt);
        slaRepo.Verify(r => r.AddAsync(It.IsAny<TicketSLA>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
