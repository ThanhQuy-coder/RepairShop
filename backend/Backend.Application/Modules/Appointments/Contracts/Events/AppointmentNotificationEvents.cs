using RepairShop.Application.Common.Events;

namespace RepairShop.Application.Modules.Appointments.Contracts.Events;

public sealed record AppointmentCreatedNotificationEvent(
    Guid AppointmentId,
    string CustomerFullName,
    DateOnly AppointmentDate) : IIntegrationEvent;

public sealed record AppointmentConfirmedNotificationEvent(
    Guid AppointmentId,
    Guid CustomerUserId,
    DateOnly AppointmentDate) : IIntegrationEvent;

public sealed record AppointmentRejectedNotificationEvent(
    Guid AppointmentId,
    Guid CustomerUserId,
    DateOnly AppointmentDate) : IIntegrationEvent;

public sealed record AppointmentCompletedNotificationEvent(
    Guid AppointmentId,
    Guid CustomerUserId,
    DateOnly AppointmentDate) : IIntegrationEvent;

public sealed record AppointmentNoShowNotificationEvent(
    Guid AppointmentId,
    Guid CustomerUserId,
    DateOnly AppointmentDate) : IIntegrationEvent;
