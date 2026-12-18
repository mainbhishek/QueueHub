using Microsoft.Extensions.DependencyInjection;
using QueueHub.Application.Auth;
using QueueHub.Application.Queues;

namespace QueueHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IQueueService, QueueService>();
        return services;
    }
}
