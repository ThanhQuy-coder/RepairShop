using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Appointments.Services;
using RepairShop.Application.Common.Behaviors;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Interfaces;

namespace RepairShop.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddApplicationBuildingBlocks();

    public static IServiceCollection AddApplicationBuildingBlocks(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
        services.AddScoped<IPostCommitEventBuffer, PostCommitEventBuffer>();
        services.AddScoped<IOtpGenerator, OtpGenerator>();

        return services;
    }
}