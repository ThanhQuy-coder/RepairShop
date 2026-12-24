using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Customers.Persistence;
using RepairShop.Application.Modules.Customers.DTOs;
using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Application.Modules.Customers.Commands;

internal sealed class UpdateCustomerCommandHandler : IRequestHandler<UpdateCustomerCommand, CustomerResponse>
{
    private readonly ICustomerRepository _customerRepository;

    public UpdateCustomerCommandHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<CustomerResponse> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByIdAsync(request.Id)
            ?? throw new NotFoundException("Khách hàng", request.Id);

        var normalizedPhone = request.Phone.Trim();
        if (!string.Equals(customer.Phone, normalizedPhone, StringComparison.Ordinal))
        {
            var existingWithPhone = await _customerRepository.GetByPhoneAsync(normalizedPhone);
            if (existingWithPhone is not null && existingWithPhone.Id != customer.Id)
                throw new DomainException($"Khách hàng với số điện thoại '{normalizedPhone}' đã tồn tại.");
        }

        customer.UpdateProfile(
            request.FullName.Trim(),
            normalizedPhone,
            string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim());

        _customerRepository.Update(customer);
        await _customerRepository.SaveChangesAsync();

        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.Phone,
            customer.Email,
            customer.Address,
            customer.CreatedAt);
    }
}
