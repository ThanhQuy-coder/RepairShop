using RepairShop.Shared.Authorization;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.DTOs;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Domain.Modules.Customers;
using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Application.Modules.Customers.Commands;

public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, CustomerResponse>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IUserLookupContract _userLookup;
    private readonly ILogger<CreateCustomerCommandHandler> _logger;
    private readonly IAppointmentRepository _appointmentRepository;

    public CreateCustomerCommandHandler(ICustomerRepository customerRepository,
        ILogger<CreateCustomerCommandHandler> logger,
        IUserLookupContract userLookup,
        IAppointmentRepository appointmentRepository)
    {
        _customerRepository = customerRepository;
        _userLookup = userLookup;
        _logger = logger;
        _appointmentRepository = appointmentRepository;
    }

    public async Task<CustomerResponse> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var existing = await _customerRepository.GetByPhoneAsync(request.Phone);
        if (existing is not null)
            throw new DomainException($"Khách hàng với số điện thoại '{request.Phone}' đã tồn tại.");

        if (request.UserId is not null)
        {
            var user = await _userLookup.GetByIdAsync(request.UserId.Value, cancellationToken)
                ?? throw new NotFoundException("Tài khoản", request.UserId.Value);

            if (user.RoleName != Roles.Customer)
                throw new DomainException($"Tài khoản '{user.Email}' không có vai trò Customer.");

            var alreadyLinked = await _customerRepository.GetByUserIdAsync(request.UserId.Value);
            if (alreadyLinked is not null)
                throw new DomainException($"Tài khoản '{user.Email}' đã liên kết với 1 hồ sơ khách hàng khác.");
        }

        Guid? linkedUserId = request.UserId;
        string? emailUser = request.Email;
        if (linkedUserId is null)
        {
            var userWithSamePhone = await _userLookup.GetByPhoneAsync(request.Phone, cancellationToken);
            if (userWithSamePhone is not null)
            {
                if (userWithSamePhone.RoleName != Roles.Customer)
                    throw new DomainException(
                        $"Số điện thoại '{request.Phone}' đang thuộc tài khoản không phải Customer.");

                var alreadyLinked = await _customerRepository.GetByUserIdAsync(userWithSamePhone.Id);
                if (alreadyLinked is not null)
                    throw new DomainException(
                        $"Tài khoản '{userWithSamePhone.Email}' đã liên kết với 1 hồ sơ khách hàng khác.");

                linkedUserId = userWithSamePhone.Id;
                emailUser = userWithSamePhone.Email;
            }
        }

        var customer = new Customer(request.FullName, request.Phone,
            emailUser, request.Address, linkedUserId);

        await _customerRepository.AddAsync(customer);
        await _customerRepository.SaveChangesAsync();

        var appointmentUpdated = await _appointmentRepository.UpdateCustomerIdAsync(request.Phone, customer.Id);

        if (appointmentUpdated > 0)
        {
            _logger.LogInformation("Cập nhật {Count} cuộc hẹn với số điện thoại {Phone} sang CustomerId: {CustomerId}",
                appointmentUpdated, request.Phone, customer.Id);
        }
        else
        {
            _logger.LogInformation("Không tìm thấy cuộc hẹn nào với số điện thoại {Phone} để cập nhật sang CustomerId: {CustomerId}",
                request.Phone, customer.Id);
        }

        return new CustomerResponse(customer.Id, customer.FullName, customer.Phone, customer.Email,
            customer.Address, customer.CreatedAt);
    }
}