using FluentMigrator.Runner;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MyToDoList.Infrastructure.Migrations;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSqlServerMigrations(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IDatabaseCreator>(new SqlServerDatabaseCreator(GetConnectionString(configuration)));
        return services.AddMigrations(configuration, runner => runner.AddSqlServer());
    }

    public static IServiceCollection AddSqliteMigrations(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IDatabaseCreator, NoOpDatabaseCreator>();
        return services.AddMigrations(configuration, runner => runner.AddSQLite());
    }

    /// <summary>Creates the database if needed and applies every migration that hasn't run yet.</summary>
    public static void MigrateDatabase(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IDatabaseCreator>().EnsureDatabaseExists();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }

    private static IServiceCollection AddMigrations(this IServiceCollection services, IConfiguration configuration,
        Action<IMigrationRunnerBuilder> addDatabase)
    {
        services.AddFluentMigratorCore()
            .ConfigureRunner(runner =>
            {
                addDatabase(runner);
                runner
                    .WithGlobalConnectionString(GetConnectionString(configuration))
                    .ScanIn(typeof(ServiceCollectionExtensions).Assembly).For.Migrations();
            });

        return services;
    }

    private static string GetConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString("Database")
        ?? throw new InvalidOperationException("Connection string 'Database' is not configured.");
}
