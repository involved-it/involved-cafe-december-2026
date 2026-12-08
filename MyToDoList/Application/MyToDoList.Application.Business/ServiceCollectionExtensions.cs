using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Abstractions.Ai;
using MyToDoList.Application.Business.CommandHandlers.GenerateToDoDescription;
using MyToDoList.Application.Business.CommandHandlers.SendChatMessage;
using MyToDoList.Application.Business.Decorators;
using MyToDoList.Application.Business.Dispatching;

namespace MyToDoList.Application.Business;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddToDoApplicationServices(this IServiceCollection services)
    {
        services.AddCommandHandlers();

        // Runs each use case in its own DI scope.
        services.AddScoped<IUseCaseDispatcher, UseCaseDispatcher>();

        // Hosts with AI (the Blazor app, via AddFoundryServices) register the real ones; TryAdd keeps those, whatever the order.
        services.TryAddSingleton<IToDoDescriptionGenerator, UnavailableToDoDescriptionGenerator>();
        services.TryAddSingleton<IToDoAssistant, UnavailableToDoAssistant>();

        return services;
    }

    private static IServiceCollection AddCommandHandlers(this IServiceCollection services)
    {
        Type[] handlerTypes = [typeof(ICommandHandler<>), typeof(ICommandHandler<,>)];

        var registrations = typeof(ServiceCollectionExtensions).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && handlerTypes.Contains(i.GetGenericTypeDefinition()))
                .Select(i => (Service: i, Implementation: t)));

        foreach (var (service, implementation) in registrations)
        {
            // The real handler, resolvable only by its concrete type...
            services.AddScoped(implementation);

            // Handlers that don't use the database skip the transaction.
            if (implementation.GetCustomAttribute<NonTransactionalAttribute>() is not null)
            {
                services.AddScoped(service, sp => sp.GetRequiredService(implementation));
                continue;
            }

            // ...wrapped in a transactional decorator, which is what consumers get for the interface.
            var decoratorDefinition = service.GetGenericTypeDefinition() == typeof(ICommandHandler<>)
                ? typeof(TransactionalCommandHandler<>)
                : typeof(TransactionalCommandHandler<,>);
            var decorator = decoratorDefinition.MakeGenericType(service.GetGenericArguments());

            services.AddScoped(service, sp =>
                ActivatorUtilities.CreateInstance(sp, decorator, sp.GetRequiredService(implementation)));
        }

        return services;
    }
}
