namespace MyToDoList.Presentation.MCP;

public enum McpTransport
{
    /// <summary>The MCP client starts this process and talks over stdin/stdout. Acts for the OS user (or <c>ToDo:UserName</c>).</summary>
    Stdio,

    /// <summary>Clients connect over Streamable HTTP on <c>/mcp</c> (stateless). Acts for the authenticated user, else the <c>X-User</c> header.</summary>
    Http
}

/// <summary>The "Mcp" section of appsettings.json: how MCP clients talk to this server.</summary>
public sealed class TransportOptions
{
    public const string SectionName = "Mcp";

    public McpTransport Transport { get; init; }

    public static TransportOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        var transport = section[nameof(Transport)];
        if (!Enum.TryParse<McpTransport>(transport, ignoreCase: true, out var parsedTransport))
            throw new InvalidOperationException(
                $"'{SectionName}:{nameof(Transport)}' must be one of: {string.Join(", ", Enum.GetNames<McpTransport>())} (was '{transport}').");

        return new TransportOptions { Transport = parsedTransport };
    }
}
