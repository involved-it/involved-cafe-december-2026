// ─────────────────────────────────────────────────────────────────────────────
// Demo 02 · Chat history (context)
//
// New: we keep a List<ChatMessage> and send the WHOLE conversation every time.
// That's all "memory" is: the model re-reads the full transcript on every call.
// Side effect: every turn costs more input tokens than the previous one. Watch the counter.
// ─────────────────────────────────────────────────────────────────────────────

using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;

DemoConsole.Header("Demo 02 · Chat history", "We send the whole conversation each time, so the model 'remembers'. Watch the input tokens grow.");

IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();

// The conversation so far. Each message has a role: User, Assistant (and later: System, Tool).
List<ChatMessage> history = [];

DemoConsole.Info("Tip: tell it your name, then ask for it again. Type /history to dump the transcript, /clear to forget.\n");

while (DemoConsole.Ask() is { } input)
{
    if (input == "/clear")
    {
        history.Clear();
        DemoConsole.Info("History cleared — the model has forgotten everything.");
        continue;
    }

    if (input == "/history")
    {
        foreach (var message in history)
        {
            DemoConsole.Info($"  [{message.Role}] {message.Text}");
        }
        continue;
    }

    // 1. Add the user's message to the history...
    history.Add(new ChatMessage(ChatRole.User, input));

    // 2. ...send the ENTIRE history...
    ChatResponse response = await client.GetResponseAsync(history);

    // 3. ...and add the model's answer, so the next turn can see it too.
    history.AddMessages(response);

    DemoConsole.Assistant(response.Text);
    DemoConsole.Info($"  ({history.Count} messages in history · {response.Usage?.InputTokenCount} input tokens this call)");
}
