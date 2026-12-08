namespace MyToDoList.Application.Abstractions.Commands.SendChatMessage;

/// <summary>Sends the user's next message to the to-do chatbot. Replies with the chatbot's answer.</summary>
/// <remarks>
/// The chatbot manages the current user's to-dos with the tools of the MyToDoList MCP server, so the list can change
/// while it answers. One message per command: the chatbot remembers the earlier messages of the same conversation.
/// </remarks>
public record SendChatMessageCommand : ICommandInterfaces<string>
{
    /// <summary>Identifies the conversation. The UI starts a new one (a new id) on "New chat" and when another user signs in.</summary>
    public required Guid ConversationId { get; init; }

    /// <summary>What the user typed.</summary>
    public required string Message { get; init; }
}
