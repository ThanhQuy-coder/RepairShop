using MediatR;
using RepairShop.Application.Modules.Identity.Contracts.Events;
using RepairShop.Application.Modules.Identity.DTOs;
using RepairShop.Application.Modules.Identity.Exceptions;
using RepairShop.Application.Modules.Identity.Persistence;
using RepairShop.Application.Modules.Identity.Services;
using RepairShop.Domain.Modules.Identity.Entities;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Identity.Commands;

internal sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand, AuthResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IPublisher _publisher;

    public RegisterCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IPublisher publisher)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _publisher = publisher;
    }

    public async Task<AuthResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var existing = await _userRepository.GetByEmailAsync(request.Email);
        if (existing is not null)
            throw new EmailAlreadyExistsException(request.Email);

        var customerRole = await _roleRepository.GetByNameAsync(Roles.Customer)
            ?? throw new InvalidOperationException("Role 'Customer' chưa được seed trong database.");

        var passwordHash = _passwordHasher.Hash(request.Password);
        var user = new User(request.FullName, request.Email, passwordHash, customerRole.Id, request.Phone);

        await _userRepository.AddAsync(user);

        // Pre-Commit Integration Event: Customers tự liên kết hồ sơ khách vãng lai trùng SĐT trong cùng giao dịch.
        await _publisher.Publish(
            new UserRegisteredIntegrationEvent(user.Id, user.FullName, user.Email, user.Phone),
            cancellationToken);

        await _userRepository.SaveChangesAsync();

        var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, customerRole.Name, user.Phone!);
        return new AuthResponse(accessToken, 3600, customerRole.Name, user.Email, user.Id);
    }
}