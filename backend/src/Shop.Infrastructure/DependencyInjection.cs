using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Infrastructure services: EF Core, Identity, file storage, email.
    /// The DbContext and Identity registrations land here in T004.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }
}
