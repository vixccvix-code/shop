using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application.Common.Behaviours;

namespace Shop.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Application layer services: use cases, validators, pipeline behaviours.
    /// Wired here so the Api project never references concrete handlers (01 §4 rule 1-2).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // 06 §3 names MediatR for use cases; the pipeline behaviours (validation, logging,
        // transaction) hang off it in T102 onward.
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        // T102: validators are discovered from this assembly and run before any handler.
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
