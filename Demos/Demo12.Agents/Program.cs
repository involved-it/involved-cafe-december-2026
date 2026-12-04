// ─────────────────────────────────────────────────────────────────────────────
// Demo 12 · Agents (Microsoft Agent Framework)
//
// New: an *agent* packages everything from the previous demos into one object:
//   model (IChatClient) + instructions (system prompt) + tools + session (chat history)
// so you stop juggling List<ChatMessage> and ChatOptions yourself.
//
// And because an agent can be exposed as a tool, agents can call other agents:
//
//                 ┌─► Barista agent  (has the menu + order tools)
//   you ─► Host ──┤
//                 └─► .NET expert agent  (answers tech questions)
//
// Needs a model that's good at choosing tools (small local models sometimes aren't).
// ─────────────────────────────────────────────────────────────────────────────

using System.ComponentModel;
using System.ClientModel;
using Demos.Shared;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;

MyChatBotConsole.Header("Demo 12 · Agents", "A host agent that delegates to a barista agent and a .NET expert agent.");

IChatClient chatClient = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();

// 1. Specialist agents. Each has its own instructions and its own tools.
AIAgent barista = chatClient.AsAIAgent(
    name: "Barista",
    description: "Knows the café menu and takes drink orders.",
    instructions: "You are the barista of the Involved Café. Use your tools for the menu and orders. Be brief.",
    tools: [AIFunctionFactory.Create(CafeTools.GetMenu), AIFunctionFactory.Create(CafeTools.PlaceOrder)]);

AIAgent dotnetExpert = chatClient.AsAIAgent(
    name: "DotNetExpert",
    description: "Answers questions about .NET, C# and Microsoft.Extensions.AI.",
    instructions: "You are a senior .NET developer. Answer technical questions accurately in at most 5 sentences, with a short code sample when useful.");

// 2. The host agent gets the specialists as tools (AsAIFunction) and decides who to ask.
AIAgent host = chatClient.AsAIAgent(
    name: "Host",
    instructions: """
        You are the host of the Involved Café meetup. You do NOT know the menu and you are not a .NET expert.
        - Anything about drinks, the menu or orders: ALWAYS call the Barista tool, never answer yourself.
        - Any .NET / C# / AI-in-.NET question: ALWAYS call the DotNetExpert tool.
        - Only small talk you handle yourself.
        Give the specialist enough context (e.g. the guest's name) and pass their answer on in a friendly way.
        """,
    tools: [new Traced(barista.AsAIFunction()), new Traced(dotnetExpert.AsAIFunction())]);

// 3. A session holds the conversation history for you (and can be serialized to resume later).
AgentSession session = await host.CreateSessionAsync();

MyChatBotConsole.Info("Try: 'Hi! I'd like something without caffeine, my name is Sam', 'What's the difference between IChatClient and an AIAgent?', 'What did I order again?'\n");

while (MyChatBotConsole.Ask() is { } input)
{
    // RunStreamingAsync works too (see demo 05).
    AgentResponse response = await host.RunAsync(input, session);
    MyChatBotConsole.Assistant(response.Text);
}

/// <summary>Wraps a tool so we can see when the host delegates to another agent. (DelegatingAIFunction = middleware for tools.)</summary>
sealed class Traced(AIFunction inner) : DelegatingAIFunction(inner)
{
    protected override ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        MyChatBotConsole.Info($"\n  🤝 Host → {Name}: {string.Join(", ", arguments.Select(a => a.Value))}");
        return base.InvokeCoreAsync(arguments, cancellationToken);
    }
}

static class CafeTools
{
    [Description("Gets the café menu with prices in euro.")]
    public static string GetMenu()
    {
        MyChatBotConsole.Info("  🔧 Barista → GetMenu()");
        return "Espresso €2.20, Flat white €3.40, Cappuccino €3.20, Hot chocolate €3.00, Rooibos tea €2.50, Decaf americano €2.60";
    }

    [Description("Places an order for a drink from the menu.")]
    public static string PlaceOrder(string drink, string customerName)
    {
        MyChatBotConsole.Info($"  🔧 Barista → PlaceOrder({drink}, {customerName})");
        return $"Order placed: {drink} for {customerName}. Ready in 3 minutes.";
    }
}
