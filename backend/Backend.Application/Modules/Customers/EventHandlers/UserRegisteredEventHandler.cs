using MediatR;
using RepairShop.Application.Modules.Customers.Persistence;
using RepairShop.Application.Modules.Identity.Contracts.Events;
using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Application.Modules.Customers.EventHandlers;

/// <summary>
/// Tự động liên kết hồ sơ khách vãng lai (Customer) cùng SĐT với tài khoản Customer mới đăng ký
/// trong cùng giao dịch lưu dữ liệu của Identity (Pre-Commit).
/// </summary>
internal sealed class UserRegisteredEventHandler(ICustomerRepository customerRepository)
    : INotificationHandler<UserRegisteredIntegrationEvent>
{
    public async Task Handle(UserRegisteredIntegrationEvent notification, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(notification.Phone))
            return;

        var customer = await customerRepository.GetByPhoneAsync(notification.Phone);
        if (customer is null)
            return;

        if (customer.UserId is not null)
            throw new DomainException(
                "Số điện thoại này đã được liên kết với một tài khoản Customer khác.");

        customer.LinkUser(notification.UserId);
        customerRepository.Update(customer);
    }
}
