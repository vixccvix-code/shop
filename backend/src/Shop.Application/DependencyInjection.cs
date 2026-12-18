using Microsoft.Extensions.DependencyInjection;

namespace Shop.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Application layer services: use cases, validators, pipeline behaviours.
    /// Wired here so the Api project never references concrete handlers (01 §4 rule 1-2).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
