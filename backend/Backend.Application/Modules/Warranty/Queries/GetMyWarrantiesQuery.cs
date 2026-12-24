using MediatR;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Warranty.Contracts;

namespace RepairShop.Application.Modules.Warranty.Queries;

public record MyWarrantyItem(
    string WarrantyCode, Guid TicketId, string TicketCode, string DeviceLabel,
    DateOnly StartDate, DateOnly EndDate, string Status, bool IsExpired);

public record GetMyWarrantiesQuery : IRequest<List<MyWarrantyItem>>;

internal sealed class GetMyWarrantiesQueryHandler(
    ICustomerLookupContract customerLookup,
    IWarrantyReadContract warrantyRead,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMyWarrantiesQuery, List<MyWarrantyItem>>
{
    public async Task<List<MyWarrantyItem>> Handle(
        GetMyWarrantiesQuery request, CancellationToken cancellationToken)
    {
        var customer = await customerLookup.GetByUserIdAsync(currentUser.UserId!.Value, cancellationToken);
        if (customer is null)
            return [];

        var warranties = await warrantyRead.GetByCustomerIdAsync(customer.Id, cancellationToken);
        return warranties
            .Select(w => new MyWarrantyItem(
                w.WarrantyCode, w.TicketId, w.TicketCode, w.DeviceLabel,
                w.StartDate, w.EndDate, w.Status, w.IsExpired))
            .ToList();
    }
}
