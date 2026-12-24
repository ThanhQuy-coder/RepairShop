using MediatR;
using RepairShop.Domain.Common;

namespace RepairShop.Application.Common.Events;

/// <summary>
/// Lớp cầu nối từ pure IDomainEvent (không phụ thuộc MediatR ở tầng Domain)
/// sang MediatR INotification để dispatcher ở tầng Infrastructure phát Pre-Commit.
/// </summary>
public sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent) : INotification
    where TDomainEvent : IDomainEvent;
