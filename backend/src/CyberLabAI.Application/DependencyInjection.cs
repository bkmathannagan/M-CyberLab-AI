using Microsoft.Extensions.DependencyInjection;

namespace CyberLabAI.Application;

/// <summary>
/// Registers Application layer services into the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Future application services, validators, and handlers will be registered here.
        return services;
    }
}
