using Microsoft.Extensions.Configuration;

namespace MyToDoList.Infrastructure.EFC;

public enum DatabaseProvider
{
    Sqlite,
    SqlServer
}

/// <summary>The "Database" section of appsettings.json: which database to use and how to reach it.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public DatabaseProvider Provider { get; init; }
    public string ConnectionString { get; init; } = string.Empty;

    public static DatabaseOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        var provider = section[nameof(Provider)];
        if (!Enum.TryParse<DatabaseProvider>(provider, ignoreCase: true, out var parsedProvider))
            throw new InvalidOperationException(
                $"'{SectionName}:{nameof(Provider)}' must be one of: {string.Join(", ", Enum.GetNames<DatabaseProvider>())} (was '{provider}').");

        var connectionString = section[nameof(ConnectionString)];
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException($"'{SectionName}:{nameof(ConnectionString)}' is not configured.");

        return new DatabaseOptions { Provider = parsedProvider, ConnectionString = connectionString };
    }
}
