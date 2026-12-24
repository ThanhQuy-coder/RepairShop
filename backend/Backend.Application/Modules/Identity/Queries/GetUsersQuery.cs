using MediatR;
using RepairShop.Application.Modules.Identity.DTOs;

namespace RepairShop.Application.Modules.Identity.Queries;

public record GetUsersQuery(string? Role, bool? IsActive,
    int Page = 1, int PageSize = 50) : IRequest<UserListResponse>;
