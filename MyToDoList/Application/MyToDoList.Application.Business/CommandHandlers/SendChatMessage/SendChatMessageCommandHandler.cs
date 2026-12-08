using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Abstractions.Ai;
using MyToDoList.Application.Abstractions.Commands.SendChatMessage;
using MyToDoList.Application.Business.Decorators;

namespace MyToDoList.Application.Business.CommandHandlers.SendChatMessage;

// No transaction: the to-dos are changed by the MCP server (each tool call is its own command, with its own
// transaction), and waiting for the model with a transaction open would block every other writer.
[NonTransactional]
public class SendChatMessageCommandHandler : ICommandHandler<SendChatMessageCommand, string>
{
    // Same limit as the chat input in the UI.
    private const int MaxMessageLength = 2000;

    private readonly IToDoAssistant _assistant;
    private readonly IUserContext _userContext;

    public SendChatMessageCommandHandler(IToDoAssistant assistant, IUserContext userContext)
    {
        _assistant = assistant;
        _userContext = userContext;
    }

    public async Task<string> HandleAsync(SendChatMessageCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Message))
            throw new ArgumentException("Type a message first.", nameof(command));

        if (command.Message.Length > MaxMessageLength)
            throw new ArgumentException($"A message can be at most {MaxMessageLength} characters long.", nameof(command));

        // Throws when nobody is signed in. The chatbot only works on the list of the user who is chatting.
        var userName = _userContext.UserName;

        return await _assistant.SendMessageAsync(userName, command.ConversationId, command.Message.Trim(), cancellationToken);
    }
}
