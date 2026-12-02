using Microsoft.Data.SqlClient;

namespace MyToDoList.Infrastructure.Migrations;

/// <summary>
/// FluentMigrator only creates tables, not the database itself (unlike EF Core's EnsureCreated).
/// This creates the database named in the connection string when it doesn't exist yet.
/// </summary>
internal sealed class SqlServerDatabaseCreator(string connectionString) : IDatabaseCreator
{
    public void EnsureDatabaseExists()
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
            return;

        builder.InitialCatalog = "master";
        using var connection = new SqlConnection(builder.ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            IF DB_ID(@name) IS NULL
            BEGIN
                DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name);
                EXEC (@sql);
            END
            """;
        command.Parameters.AddWithValue("@name", databaseName);
        command.ExecuteNonQuery();
    }
}

internal interface IDatabaseCreator
{
    void EnsureDatabaseExists();
}

/// <summary>SQLite creates the database file on first connection, so there is nothing to do.</summary>
internal sealed class NoOpDatabaseCreator : IDatabaseCreator
{
    public void EnsureDatabaseExists() { }
}
