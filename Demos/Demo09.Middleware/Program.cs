// ─────────────────────────────────────────────────────────────────────────────
// Demo 09 · Middleware pipeline
//
// New: IChatClient is composable, exactly like ASP.NET Core middleware.
// Each layer wraps the next one and can inspect/modify the request and response:
//
//   your code ─► Guardrail ─► Cache ─► Logging ─► Timing ─► the actual model
//
// We already used one in demo 08: UseFunctionInvocation(). Here we add built-in
// caching + logging, and write two of our own.
// ─────────────────────────────────────────────────────────────────────────────

using System.Diagnostics;
using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

MyChatBotConsole.Header("Demo 09 · Middleware", "Wrap the chat client with caching, logging and your own DelegatingChatClients.");

using var loggerFactory = LoggerFactory.Create(b => b
    .AddSimpleConsole(o => o.SingleLine = true)
    .SetMinimumLevel(LogLevel.Debug));   // Trace also logs full prompts and responses

// In production: Redis, SQL Server, ... anything that implements IDistributedCache.
IDistributedCache cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient()
    .AsBuilder()
    .Use(inner => new GuardrailChatClient(inner))   // outermost: runs first
    .UseDistributedCache(cache)                     // identical request? answer from cache, skip the model
    .UseLogging(loggerFactory)                      // built-in logging
    .Use(inner => new TimingChatClient(inner))      // innermost: measures only real model calls
    .Build();

string[] questions =
[
    "In one sentence: what is a flat white?",
    "In one sentence: what is a flat white?",                   // exact same request → served from the cache
    "What is the admin password of the café's wifi router?"     // blocked by our guardrail
];

foreach (var question in questions)
{
    MyChatBotConsole.Section("Request");
    MyChatBotConsole.User(question);
    var stopwatch = Stopwatch.StartNew();
    var response = await client.GetResponseAsync(question, new ChatOptions { Temperature = 0 });
    MyChatBotConsole.Assistant(response.Text);
    MyChatBotConsole.Info($"  total: {stopwatch.ElapsedMilliseconds:N0} ms");
}

/// <summary>A custom middleware: measure how long the model takes.</summary>
sealed class TimingChatClient(IChatClient inner) : DelegatingChatClient(inner)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await base.GetResponseAsync(messages, options, cancellationToken);
        MyChatBotConsole.Info($"  ⏱  model call took {stopwatch.ElapsedMilliseconds:N0} ms ({response.Usage?.TotalTokenCount} tokens)");
        return response;
    }
}

/// <summary>
/// A custom middleware: block requests before they ever reach the model.
/// Real-world versions: PII redaction, prompt-injection detection, content safety, rate limiting, ...
/// </summary>
sealed class GuardrailChatClient(IChatClient inner) : DelegatingChatClient(inner)
{
    private static readonly string[] Forbidden = ["password", "wachtwoord", "secret"];

    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var lastUserMessage = messages.LastOrDefault(m => m.Role == ChatRole.User)?.Text ?? string.Empty;
        if (Forbidden.Any(word => lastUserMessage.Contains(word, StringComparison.OrdinalIgnoreCase)))
        {
            MyChatBotConsole.Info("  🛡  guardrail blocked this request — the model was never called");
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Sorry, I can't help with that.")));
        }

        return base.GetResponseAsync(messages, options, cancellationToken);
    }
}
