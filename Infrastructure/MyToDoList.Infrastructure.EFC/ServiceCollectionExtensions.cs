using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Abstractions.Persistence;
using MyToDoList.Core.Domain;
using MyToDoList.Infrastructure.EFC.Repositories;

namespace MyToDoList.Infrastructure.EFC;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the DbContext for the provider in the "Database" section, plus repositories and query handlers.</summary>
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        var database = DatabaseOptions.FromConfiguration(configuration);

        services.AddDbContext<ToDoDbContext>(options =>
        {
            switch (database.Provider)
            {
                case DatabaseProvider.Sqlite:
                    options.UseSqlite(database.ConnectionString);
                    break;
                case DatabaseProvider.SqlServer:
                    options.UseSqlServer(database.ConnectionString);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported database provider '{database.Provider}'.");
            }
        });

        services.AddRepositories();
        services.AddQueryHandlers();

        return services;
    }

    /// <summary>
    /// Creates the database and its tables from the EF Core model when they don't exist yet.
    /// Kept simple on purpose (demo app): no migrations, so a model change means deleting the database.
    /// </summary>
    public static void EnsureDatabaseCreated(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ToDoDbContext>().Database.EnsureCreated();
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IRepository<ToDoList, string>, ToDoListBaseRepository>();
        services.AddScoped<IUnitOfWork, EntifyFrameWorkCoreUnitOfWork>();

        return services;
    }

    private static IServiceCollection AddQueryHandlers(this IServiceCollection services)
    {
        var registrations = typeof(ServiceCollectionExtensions).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IQueryHandler<,>))
                .Select(i => (Service: i, Implementation: t)));

        foreach (var (service, implementation) in registrations)
            services.AddScoped(service, implementation);

        return services;
    }
}
