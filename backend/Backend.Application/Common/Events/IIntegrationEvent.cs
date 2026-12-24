using MediatR;

namespace RepairShop.Application.Common.Events;

/// <summary>
/// Hợp đồng gốc cho các Integration Events giao tiếp nội bộ giữa các modules.
/// </summary>
public interface IIntegrationEvent : INotification
{
}
