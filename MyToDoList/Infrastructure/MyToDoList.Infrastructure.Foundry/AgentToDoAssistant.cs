using System.Collections.Concurrent;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using MyToDoList.Application.Abstractions.Ai;

namespace MyToDoList.Infrastructure.Foundry;

/// <summary>The to-do chatbot: a Microsoft Agent Framework agent with the tools of the MyToDoList MCP server.</summary>
/// <remarks>
/// <para>
/// The agent never touches the database itself: it calls the MCP server's tools (get_my_todos, add_todo, ...), which
/// run the same commands and queries as this app. That's demo 11 + demo 12, inside the app.
/// </para>
/// <para>
/// The MCP server acts for a single user (see <see cref="ToDoMcpClientFactory"/>), so every user gets their own MCP
/// client and agent. Every conversation gets its own <see cref="AgentSession"/>, which holds the chat history.
/// Both are kept in memory: a restart forgets all conversations.
/// </para>
/// </remarks>
internal sealed class AgentToDoAssistant : IToDoAssistant, IAsyncDisposable
{
    private readonly IChatClient _chatClient;
    private readonly ToDoMcpClientFactory _mcpClientFactory;

    // Per user: the MCP client (with Stdio: a running server process) and the agent that uses its tools.
    private readonly ConcurrentDictionary<string, Lazy<Task<UserAgent>>> _agents = new();

    // Per conversation: the session, i.e. the chat history the agent re-sends to the model on every message.
    private readonly ConcurrentDictionary<(string UserName, Guid ConversationId), AgentSession> _sessions = new();

    public AgentToDoAssistant(IChatClient chatClient, ToDoMcpClientFactory mcpClientFactory)
    {
        _chatClient = chatClient;
        _mcpClientFactory = mcpClientFactory;
    }

    public async Task<string> SendMessageAsync(string userName, Guid conversationId, string message,
        CancellationToken cancellationToken)
    {
        var agent = await GetAgentAsync(userName, cancellationToken);
        var session = await GetSessionAsync(agent, userName, conversationId, cancellationToken);

        // The agent sends the history + this message to the model, runs the MCP tools the model asks for,
        // and loops until the model has its answer. The session then also holds this exchange.
        var response = await agent.RunAsync(message, session, cancellationToken: cancellationToken);

        return response.Text.Trim();
    }

    private async Task<AIAgent> GetAgentAsync(string userName, CancellationToken cancellationToken)
    {
        // Lazy: when two messages arrive at once, only one MCP server is started for this user.
        var lazy = _agents.GetOrAdd(userName, name => new Lazy<Task<UserAgent>>(() => CreateAgentAsync(name)));

        try
        {
            return (await lazy.Value.WaitAsync(cancellationToken)).Agent;
        }
        catch (Exception) when (lazy.Value.IsFaulted)
        {
            // Don't cache the failure (e.g. the MCP server wasn't built yet): the next message tries again.
            _agents.TryRemove(KeyValuePair.Create(userName, lazy));
            throw;
        }
    }

    private async Task<UserAgent> CreateAgentAsync(string userName)
    {
        // Shared by all messages of this user, so a cancelled message must not cancel it.
        var mcp = await _mcpClientFactory.CreateAsync(userName, CancellationToken.None);

        try
        {
            // Every McpClientTool IS an AIFunction: the agent can call it like any C# tool.
            var tools = await mcp.ListToolsAsync();

            AIAgent agent = _chatClient.AsAIAgent(
                name: "ToDoAssistant",
                description: "Manages the to-do list of the signed-in user.",
                instructions: $"""
                    You are the assistant of the "My To-Do List" app. You help {userName} manage their own to-do list.
                    - Always use the tools to read or change to-dos. Never guess what is on the list.
                    - To update or delete a to-do you need its key: call get_my_todos first. Never show keys (GUIDs) to the user.
                    - When it is not clear which to-do the user means, ask before you change or delete anything.
                    - When the user adds a to-do without a description, write a short, useful one yourself.
                    - Everybody's to-dos (get_all_todos) can be read, but only {userName}'s own to-dos can be changed.
                    - After changing the list, say in one sentence what you did.
                    - Answer in the user's language, short and friendly. Plain text, no markdown: use "- " for lists.
                    Today is {DateTime.Now:dddd d MMMM yyyy}.
                    """,
                tools: [.. tools]);

            return new UserAgent(mcp, agent);
        }
        catch
        {
            await mcp.DisposeAsync();
            throw;
        }
    }

    private async Task<AgentSession> GetSessionAsync(AIAgent agent, string userName, Guid conversationId,
        CancellationToken cancellationToken)
    {
        var key = (userName, conversationId);

        if (_sessions.TryGetValue(key, out var session))
            return session;

        // A new conversation: an empty session. (A real app could store it with agent.SerializeSessionAsync.)
        session = await agent.CreateSessionAsync(cancellationToken);

        return _sessions.GetOrAdd(key, session);
    }

    /// <summary>Stops the MCP server processes when the app stops.</summary>
    public async ValueTask DisposeAsync()
    {
        foreach (var lazy in _agents.Values)
        {
            if (lazy.IsValueCreated && lazy.Value.IsCompletedSuccessfully)
                await lazy.Value.Result.Mcp.DisposeAsync();
        }
    }

    private sealed record UserAgent(McpClient Mcp, AIAgent Agent);
}
