using RepairShop.Application.Common.Events;

namespace RepairShop.Application.Modules.Customers.Contracts.Events;

/// <summary>
/// Pre-Commit Integration Event phát ra sau khi lưu hồ sơ Customer mới (trong cùng IUnitOfWork transaction)
/// để module Appointments backfill CustomerId cho các lịch hẹn cùng SĐT.
/// </summary>
public sealed record CustomerCreatedIntegrationEvent(
    Guid CustomerId,
    string Phone,
    Guid? UserId) : IIntegrationEvent;
