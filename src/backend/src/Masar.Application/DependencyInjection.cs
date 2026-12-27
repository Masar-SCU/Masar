using System.Reflection;
using FluentValidation;
using MediatR;
using Masar.Application.Auth.Common;
using Masar.Application.Common.Behaviors;
using Microsoft.Extensions.DependencyInjection;

namespace Masar.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddSingleton<PasswordConfirmationGuard>();

        return services;
    }
}
