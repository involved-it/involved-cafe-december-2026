// ─────────────────────────────────────────────────────────────────────────────
// Demo 02 · Hello, model
//
// The smallest possible call: one prompt in, one answer out.
// Every call is completely independent — the model has NO memory.
// That's not a bug: an LLM API is stateless. "Memory" is something *we* build (demo 03).
// ─────────────────────────────────────────────────────────────────────────────

using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;

MyChatBotConsole.Header("Demo 02 · Hello, model", "One prompt, one answer. No history, so the model forgets everything between calls.");

// 1. OpenAIClient (OpenAI SDK) talks to any OpenAI-compatible endpoint: Azure AI Foundry, Foundry Local, ...
// 2. .GetChatClient(model) picks the model (on Azure: your deployment name).
// 3. .AsIChatClient() turns it into IChatClient, the Microsoft.Extensions.AI abstraction all demos use.
// Endpoint, model and key come from Demos.Shared/AiConfig.cs.
IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();

// 1. A single question.
const string first = "Hi! My name is Sam and I drink my coffee black. Say hello back in one sentence.";
MyChatBotConsole.User(first);
ChatResponse response = await client.GetResponseAsync(first);
MyChatBotConsole.Assistant(response.Text);

// 2. A second, unrelated call. The model never saw the first message...
const string second = "What's my name and how do I take my coffee?";
MyChatBotConsole.User(second);
response = await client.GetResponseAsync(second);
MyChatBotConsole.Assistant(response.Text);

MyChatBotConsole.Info($"\nTokens used for that last call: {response.Usage?.InputTokenCount} in / {response.Usage?.OutputTokenCount} out");

// 3. Try it yourself: every line is a brand-new conversation.
MyChatBotConsole.Section("Your turn (every question stands alone — empty line to quit)");
while (MyChatBotConsole.Ask() is { } question)
{
    MyChatBotConsole.Assistant((await client.GetResponseAsync(question)).Text);
}
