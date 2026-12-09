using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application;

public static class DependencyInjection
{
    /// <summary>Registers the dispatcher and every command and query handler in this assembly.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddSingleton<IClock, SystemClock>();

        var handlerTypes = new[] { typeof(ICommandHandler<>), typeof(IQueryHandler<,>) };
        foreach (var type in typeof(DependencyInjection).Assembly.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false }))
        {
            foreach (var contract in type.GetInterfaces().Where(i => i.IsGenericType && handlerTypes.Contains(i.GetGenericTypeDefinition())))
            {
                services.AddScoped(contract, type);
            }
        }
        return services;
    }
}
