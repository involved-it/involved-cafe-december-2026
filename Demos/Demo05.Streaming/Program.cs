// ─────────────────────────────────────────────────────────────────────────────
// Demo 05 · Streaming
//
// New: GetStreamingResponseAsync instead of GetResponseAsync.
// Tokens are shown as soon as the model produces them — the "typing" effect you know
// from ChatGPT. Same total time, but the first word appears much sooner.
// ─────────────────────────────────────────────────────────────────────────────

using System.Diagnostics;
using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;

MyChatBotConsole.Header("Demo 05 · Streaming", "Words appear as they are generated. Compare time-to-first-token with the total time.");

IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();

List<ChatMessage> history =
[
    new(ChatRole.System, "You are Bean, the barista of the Involved Café. You love telling stories about coffee.")
];

MyChatBotConsole.Info("Tip: ask something long, e.g. 'Tell me the history of espresso in 10 sentences.'\n");

while (MyChatBotConsole.Ask() is { } input)
{
    history.Add(new(ChatRole.User, input));

    var stopwatch = Stopwatch.StartNew();
    TimeSpan? firstToken = null;
    List<ChatResponseUpdate> updates = [];

    MyChatBotConsole.AssistantPrefix();
    await foreach (ChatResponseUpdate update in client.GetStreamingResponseAsync(history))
    {
        firstToken ??= stopwatch.Elapsed;
        Console.Write(update.Text);   // each update is a small chunk: a word, part of a word, ...
        updates.Add(update);
    }
    Console.WriteLine();

    // Stitch the chunks back together into one ChatResponse and keep it in the history.
    ChatResponse response = updates.ToChatResponse();
    history.AddMessages(response);

    MyChatBotConsole.Info($"  first token after {firstToken?.TotalMilliseconds:N0} ms · complete after {stopwatch.ElapsedMilliseconds:N0} ms · {updates.Count} chunks");
}
