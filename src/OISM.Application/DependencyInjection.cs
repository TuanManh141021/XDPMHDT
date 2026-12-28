using Microsoft.Extensions.DependencyInjection;

namespace OISM.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // MediatR, FluentValidation and pipeline behaviors will be registered here in upcoming tasks.
        return services;
    }
}
