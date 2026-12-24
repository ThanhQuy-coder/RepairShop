using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Modules.Appointments.Contracts.Events;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Notifications.EventHandlers;
using RepairShop.Application.Modules.Notifications.Persistence;
using RepairShop.Application.Modules.Quotes.Contracts.Events;
using RepairShop.Application.Modules.SLA.Contracts.Events;
using RepairShop.Application.Modules.Tickets.Contracts.Events;
using RepairShop.Domain.Modules.Notifications.Entities;
using RepairShop.Infrastructure.Modules.Notifications.Services;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Shared.Authorization;

namespace RepairShop.UnitTests.Application.Notifications;

public class NotificationEventHandlersTests
{
    [Fact]
    public async Task TicketAssignedEventHandler_PersistsNotificationAndPushesRealtime()
    {
        var techId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        var repo = new Mock<INotificationRepository>();
        var userLookup = new Mock<IUserLookupContract>();
        var pusher = new Mock<INotificationPusher>();
        var service = new NotificationService(
            repo.Object, userLookup.Object, pusher.Object, NullLogger<NotificationService>.Instance);

        var handler = new TicketAssignedNotificationEventHandler(service);
        await handler.Handle(new TicketAssignedNotificationEvent(ticketId, "RT-20261224-0001", techId), CancellationToken.None);

        repo.Verify(r => r.AddAsync(It.Is<Notification>(n =>
            n.UserId == techId &&
            n.Type == NotificationTypes.TicketAssigned &&
            n.RelatedEntityType == "Ticket" &&
            n.RelatedEntityId == ticketId)), Times.Once);
        repo.Verify(r => r.SaveChangesAsync(), Times.Once);
        pusher.Verify(p => p.PushToUserAsync(techId, It.IsAny<object>()), Times.Once);
    }

    [Fact]
    public async Task AppointmentCreatedEventHandler_NotifiesAllReceptionists()
    {
        var r1 = Guid.NewGuid();
        var r2 = Guid.NewGuid();
        var apptId = Guid.NewGuid();
        var repo = new Mock<INotificationRepository>();
        var userLookup = new Mock<IUserLookupContract>();
        userLookup.Setup(u => u.GetUserIdsByRoleAsync(Roles.Receptionist, It.IsAny<CancellationToken>()))
            .ReturnsAsync([r1, r2]);
        var pusher = new Mock<INotificationPusher>();
        var service = new NotificationService(
            repo.Object, userLookup.Object, pusher.Object, NullLogger<NotificationService>.Instance);

        var handler = new AppointmentCreatedNotificationEventHandler(service);
        await handler.Handle(
            new AppointmentCreatedNotificationEvent(apptId, "Nguyễn Văn A", new DateOnly(2026, 12, 30)),
            CancellationToken.None);

        repo.Verify(r => r.AddAsync(It.Is<Notification>(n => n.Type == NotificationTypes.AppointmentCreated && n.RelatedEntityId == apptId)), Times.Exactly(2));
        pusher.Verify(p => p.PushToUserAsync(r1, It.IsAny<object>()), Times.Once);
        pusher.Verify(p => p.PushToUserAsync(r2, It.IsAny<object>()), Times.Once);
    }

    [Fact]
    public async Task SlaOverdueEventHandler_NotifiesAdminReceptionistAndAssignedTechnician()
    {
        var techId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        var notifications = new Mock<INotificationService>();

        var handler = new SlaOverdueNotificationEventHandler(notifications.Object);
        await handler.Handle(
            new SlaOverdueNotificationEvent(ticketId, "RT-20261224-0099", techId),
            CancellationToken.None);

        notifications.Verify(n => n.CreateForRoleAsync(
            Roles.Admin, "SLA_OVERDUE", It.IsAny<string>(), It.IsAny<string>(), "RepairTicket", ticketId), Times.Once);
        notifications.Verify(n => n.CreateForRoleAsync(
            Roles.Receptionist, "SLA_OVERDUE", It.IsAny<string>(), It.IsAny<string>(), "RepairTicket", ticketId), Times.Once);
        notifications.Verify(n => n.CreateAsync(
            techId, "SLA_OVERDUE", It.IsAny<string>(), It.IsAny<string>(), "RepairTicket", ticketId), Times.Once);
    }

    [Fact]
    public async Task NotificationPusherFailure_DoesNotThrowOrRollbackSavedNotification()
    {
        var techId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        var repo = new Mock<INotificationRepository>();
        var userLookup = new Mock<IUserLookupContract>();
        var pusher = new Mock<INotificationPusher>();
        pusher.Setup(p => p.PushToUserAsync(It.IsAny<Guid>(), It.IsAny<object>()))
            .ThrowsAsync(new InvalidOperationException("SignalR disconnected"));

        var service = new NotificationService(
            repo.Object, userLookup.Object, pusher.Object, NullLogger<NotificationService>.Instance);

        var handler = new QuoteApprovedNotificationEventHandler(service);
        var ex = await Record.ExceptionAsync(() =>
            handler.Handle(new QuoteApprovedNotificationEvent(ticketId, "RT-1", techId), CancellationToken.None));

        Assert.Null(ex);
        repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task PostCommitDispatchFailure_InAppDbContextAndUnitOfWork_IsSwallowedAndDoesNotPropagate()
    {
        var buffer = new PostCommitEventBuffer();
        var publisher = new Mock<MediatR.IPublisher>();
        publisher.Setup(p => p.Publish(It.IsAny<IIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Notification DB unavailable"));

        var options = new DbContextOptionsBuilder<AppDbContext>().Options;
        await using var context = new AppDbContext(options, publisher.Object, buffer, NullLogger<AppDbContext>.Instance);

        // 1. AppDbContext post-commit dispatch isolates handler failure
        buffer.Enqueue(new TicketDeliveredNotificationEvent(Guid.NewGuid(), "RT-20261224-0010", Guid.NewGuid()));
        var ctxMethod = typeof(AppDbContext).GetMethod(
            "DispatchPostCommitEventsAsync", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(ctxMethod);
        var ctxEx = await Record.ExceptionAsync(() => (Task)ctxMethod!.Invoke(context, [CancellationToken.None])!);
        Assert.Null(ctxEx);
        Assert.Empty(buffer.Drain());

        // 2. UnitOfWork post-commit dispatch isolates handler failure
        var uow = new UnitOfWork(context, publisher.Object, buffer, NullLogger<UnitOfWork>.Instance);
        buffer.Enqueue(new TicketDeliveredNotificationEvent(Guid.NewGuid(), "RT-20261224-0011", Guid.NewGuid()));
        var uowMethod = typeof(UnitOfWork).GetMethod(
            "DispatchPostCommitEventsAsync", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(uowMethod);
        var uowEx = await Record.ExceptionAsync(() => (Task)uowMethod!.Invoke(uow, [CancellationToken.None])!);
        Assert.Null(uowEx);
        Assert.Empty(buffer.Drain());

        publisher.Verify(p => p.Publish(It.IsAny<IIntegrationEvent>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
