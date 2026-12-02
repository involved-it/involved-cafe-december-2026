using MyToDoList.Application.Abstractions;

namespace MyToDoList.Presentation.MCP.Security;

/// <summary>
/// Resolves the current user for the stdio transport: the user that is logged in to the operating system
/// (<c>$USER</c> on macOS/Linux, <c>%USERNAME%</c> on Windows).
/// </summary>
/// <remarks>
/// The MCP client starts the server process on the user's own machine, so the OS user is who we act for.
/// Set <c>ToDo:UserName</c> (or the <c>ToDo__UserName</c> environment variable) to act as someone else,
/// e.g. to demo two users side by side.
/// </remarks>
public sealed class ConfigurationUserContext : IUserContext
{
    public const string UserNameKey = "ToDo:UserName";

    private readonly IConfiguration _configuration;

    public ConfigurationUserContext(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string UserName
    {
        get
        {
            var configured = _configuration[UserNameKey]?.Trim();

            return string.IsNullOrEmpty(configured) ? Environment.UserName : configured;
        }
    }
}
