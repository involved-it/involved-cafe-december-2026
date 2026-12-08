using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;

namespace MyToDoList.Infrastructure.Foundry;

/// <summary>
/// Connects to the MyToDoList MCP server on behalf of one user, the same way the server's own README describes.
/// "ToDoMcp:Transport" in appsettings.json picks how: Stdio starts it as a child process (like demo 11),
/// Http reaches a running server by URL.
/// </summary>
/// <remarks>The server acts for one user: <c>ToDo__UserName</c> with stdio, the <c>X-User</c> header over HTTP.</remarks>
internal sealed class ToDoMcpClientFactory
{
    private readonly ToDoMcpOptions _options;
    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    public ToDoMcpClientFactory(ToDoMcpOptions options, IHostEnvironment environment, IConfiguration configuration)
    {
        _options = options;
        _environment = environment;
        _configuration = configuration;
    }

    public async Task<McpClient> CreateAsync(string userName, CancellationToken cancellationToken)
    {
        IClientTransport transport = _options.Transport switch
        {
            ToDoMcpTransport.Stdio => CreateStdioTransport(userName),
            ToDoMcpTransport.Http => CreateHttpTransport(userName),
            _ => throw new InvalidOperationException($"Unsupported MCP transport '{_options.Transport}'.")
        };

        try
        {
            return await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new InvalidOperationException(_options.Transport == ToDoMcpTransport.Stdio
                ? "Could not start the MyToDoList MCP server. Build the whole solution first: it is started with --no-build."
                : $"Could not reach the MyToDoList MCP server at {_options.Url}.", ex);
        }
    }

    private StdioClientTransport CreateStdioTransport(string userName)
        => new(new StdioClientTransportOptions
    {
        Name = $"my-todos ({userName})",
        Command = "dotnet",
        // --no-build: build output on stdout would corrupt the MCP protocol (and it starts faster).
        Arguments =
        [
            "run", "--project", Path.GetFullPath(Path.Combine(_environment.ContentRootPath, _options.Project)),
            "--no-launch-profile", "--no-build"
        ],
        // The same working directory as this app, so a relative SQLite path points at the same todos.db.
        WorkingDirectory = Directory.GetCurrentDirectory(),
        EnvironmentVariables = new Dictionary<string, string?>
        {
            ["DOTNET_ENVIRONMENT"] = "Development",
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            // Inherited from this app's launch profile; the MCP server doesn't need a URL with stdio.
            ["ASPNETCORE_URLS"] = null,
            // We talk to it over stdin/stdout, whatever its appsettings say.
            ["Mcp__Transport"] = "Stdio",
            // The user the MCP server acts for.
            ["ToDo__UserName"] = userName,
            // The same database as this app, so the to-dos the chatbot adds show up in the UI.
            ["Database__Provider"] = _configuration["Database:Provider"],
            ["Database__ConnectionString"] = _configuration["Database:ConnectionString"]
        }
    });

    private HttpClientTransport CreateHttpTransport(string userName)
        => new(new HttpClientTransportOptions
    {
        Name = $"my-todos ({userName})",
        Endpoint = new Uri(_options.Url),
        // A stand-in for real authentication, exactly like the Web API (see the MCP server's HttpUserContext).
        AdditionalHeaders = new Dictionary<string, string> { ["X-User"] = userName }
    });
}

public enum ToDoMcpTransport
{
    /// <summary>Start the MCP server as a child process and talk over stdin/stdout ("ToDoMcp:Project").</summary>
    Stdio,

    /// <summary>Connect to a running MCP server over Streamable HTTP ("ToDoMcp:Url").</summary>
    Http
}

/// <summary>"ToDoMcp" in appsettings.json: how the chatbot reaches the MyToDoList MCP server.</summary>
public sealed class ToDoMcpOptions
{
    public const string SectionName = "ToDoMcp";

    public ToDoMcpTransport Transport { get; init; }

    /// <summary>Stdio: the MCP server's project folder (relative to this app's folder), started with <c>dotnet run</c>.</summary>
    public string Project { get; init; } = "../MyToDoList.Presentation.MCP";

    /// <summary>Http: the Streamable HTTP endpoint of the running MCP server, e.g. https://&lt;host&gt;/mcp.</summary>
    public string Url { get; init; } = string.Empty;

    public static ToDoMcpOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        var defaults = new ToDoMcpOptions();

        var transport = section[nameof(Transport)];
        if (!Enum.TryParse<ToDoMcpTransport>(transport, ignoreCase: true, out var parsedTransport))
            throw new InvalidOperationException(
                $"'{SectionName}:{nameof(Transport)}' must be one of: {string.Join(", ", Enum.GetNames<ToDoMcpTransport>())} (was '{transport}').");

        var url = section[nameof(Url)] ?? defaults.Url;
        if (parsedTransport == ToDoMcpTransport.Http && string.IsNullOrWhiteSpace(url))
            throw new InvalidOperationException($"'{SectionName}:{nameof(Url)}' is not configured (needed for the Http transport).");

        return new ToDoMcpOptions
        {
            Transport = parsedTransport,
            Project = section[nameof(Project)] ?? defaults.Project,
            Url = url
        };
    }
}
