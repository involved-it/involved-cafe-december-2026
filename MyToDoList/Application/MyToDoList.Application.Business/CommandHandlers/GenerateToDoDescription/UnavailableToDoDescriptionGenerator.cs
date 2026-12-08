using MyToDoList.Application.Abstractions.Ai;

namespace MyToDoList.Application.Business.CommandHandlers.GenerateToDoDescription;

/// <summary>
/// Fallback for hosts that don't register an AI implementation (Web API, MCP server).
/// </summary>
/// <remarks>
/// Without it, those hosts would not even start in Development: ASP.NET Core then checks at startup that every
/// registered service can be created, including <see cref="GenerateToDoDescriptionCommandHandler"/>.
/// </remarks>
internal sealed class UnavailableToDoDescriptionGenerator : IToDoDescriptionGenerator
{
    public Task<string> GenerateDescriptionAsync(string title, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Generating descriptions is not configured in this application.");
}
