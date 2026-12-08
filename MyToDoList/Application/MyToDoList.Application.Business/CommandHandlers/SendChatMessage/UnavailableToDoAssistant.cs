using MyToDoList.Application.Abstractions.Ai;

namespace MyToDoList.Application.Business.CommandHandlers.SendChatMessage;

/// <summary>
/// Fallback for hosts that don't register an AI implementation (Web API, MCP server).
/// </summary>
/// <remarks>
/// Without it, those hosts would not even start in Development: ASP.NET Core then checks at startup that every
/// registered service can be created, including <see cref="SendChatMessageCommandHandler"/>.
/// </remarks>
internal sealed class UnavailableToDoAssistant : IToDoAssistant
{
    public Task<string> SendMessageAsync(string userName, Guid conversationId, string message, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The chatbot is not configured in this application.");
}
