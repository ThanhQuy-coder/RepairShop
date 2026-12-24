using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Warranty.Contracts;

namespace RepairShop.Application.Modules.Warranty.Queries;

public record PublicWarrantyTrackingResponse(
    string WarrantyCode,
    string TicketCode,
    string DeviceLabel,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    bool IsExpired,
    string? PackageName,
    string? Terms);

public record TrackWarrantyByCodeQuery(string WarrantyCode) : IRequest<PublicWarrantyTrackingResponse>;

internal sealed class TrackWarrantyByCodeQueryHandler(IWarrantyReadContract warrantyRead)
    : IRequestHandler<TrackWarrantyByCodeQuery, PublicWarrantyTrackingResponse>
{
    public async Task<PublicWarrantyTrackingResponse> Handle(
        TrackWarrantyByCodeQuery request, CancellationToken cancellationToken)
    {
        var view = await warrantyRead.GetByWarrantyCodeForPublicAsync(
            request.WarrantyCode, cancellationToken)
            ?? throw new NotFoundException("Bảo hành", request.WarrantyCode);

        return new PublicWarrantyTrackingResponse(
            view.WarrantyCode,
            view.TicketCode,
            view.DeviceLabel,
            view.StartDate,
            view.EndDate,
            view.Status,
            view.IsExpired,
            view.PackageName,
            view.Terms);
    }
}
