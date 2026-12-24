using MediatR;
using RepairShop.Application.Modules.Identity.DTOs;

namespace RepairShop.Application.Modules.Identity.Commands;

public record CreateUserCommand(
    string FullName,
    string Email,
    string? Phone,
    string Role,
    string Password) : IRequest<UserListItemResponse>;

public record SetUserStatusCommand(Guid Id, bool IsActive) : IRequest<UserListItemResponse>;

public record SetUserRoleCommand(Guid Id, string Role) : IRequest<UserListItemResponse>;
