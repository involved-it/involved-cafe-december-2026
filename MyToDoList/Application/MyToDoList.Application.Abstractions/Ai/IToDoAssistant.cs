namespace MyToDoList.Application.Abstractions.Ai;

/// <summary>
/// A chatbot that manages a user's to-do list (implemented with an AI agent and the MyToDoList MCP server in the
/// infrastructure layer).
/// </summary>
public interface IToDoAssistant
{
    /// <summary>Sends the next message of a conversation and returns the answer.</summary>
    /// <param name="userName">Whose to-do list the chatbot works on.</param>
    /// <param name="conversationId">Messages with the same id share their history: the chatbot remembers them.</param>
    /// <param name="message">What the user typed.</param>
    /// <param name="cancellationToken">Cancels waiting for the answer.</param>
    Task<string> SendMessageAsync(string userName, Guid conversationId, string message, CancellationToken cancellationToken);
}
