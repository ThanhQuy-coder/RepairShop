namespace RepairShop.Domain.Common;

/// <summary>
/// Marker interface thuần C# cho Domain Events bên trong 1 Bounded Context.
/// Không phụ thuộc MediatR hoặc thư viện ngoài để giữ Backend.Domain thuần khiết.
/// </summary>
public interface IDomainEvent
{
    DateTime OccurredAtUtc { get; }
}
