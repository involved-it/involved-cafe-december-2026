// ─────────────────────────────────────────────────────────────────────────────
// Demo 01 · Connecting to an AI model
//
// Everything in these demos talks to an IChatClient (Microsoft.Extensions.AI).
// Here are a few ways to get one: in the cloud (Azure AI Foundry) or on your own
// machine (Foundry Local, Ollama). After that, the code that uses it is identical.
// ─────────────────────────────────────────────────────────────────────────────

using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;

MyChatBotConsole.Header("Demo 01 · Connecting to an AI", "Several ways to get an IChatClient. The code that uses it stays the same.");

// 1. Azure AI Foundry (cloud): OpenAI SDK + endpoint, deployment name and API key.
//    This is the client demos 02-12 use (values in Demos.Shared/AiConfig.cs).
IChatClient azure = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();

// 2. Foundry Local: the same OpenAI SDK, just a local endpoint. No real key needed.
//    foundry model run phi-4-mini      → foundry service status shows the port
IChatClient foundryLocal = new OpenAIClient(new ApiKeyCredential("local"), new OpenAIClientOptions { Endpoint = new Uri("http://localhost:5273/v1") })
    .GetChatClient("phi-4-mini")
    .AsIChatClient();

// 3. Ollama through its OpenAI-compatible endpoint: again the same OpenAI SDK.
//    ollama pull qwen3-coder:30b
IChatClient ollamaViaOpenAi = new OpenAIClient(new ApiKeyCredential("local"), new OpenAIClientOptions { Endpoint = new Uri("http://localhost:11434/v1") })
    .GetChatClient("qwen3-coder:30b")
    .AsIChatClient();

// 4. Ollama through its own library (OllamaSharp): no OpenAI SDK at all.
//    OllamaApiClient implements IChatClient itself.
IChatClient ollamaNative = new OllamaApiClient(new Uri("http://localhost:11434"), "qwen3-coder:30b");

// Same question, same code, four different clients.
const string question = "In one short sentence: which model are you, and who made you?";
MyChatBotConsole.User(question);

foreach (var (name, client) in new[] { ("Azure AI Foundry", azure), ("Foundry Local", foundryLocal), ("Ollama (OpenAI SDK)", ollamaViaOpenAi), ("Ollama (OllamaSharp)", ollamaNative) })
{
    MyChatBotConsole.Section(name);
    try
    {
        ChatResponse response = await client.GetResponseAsync(question);
        MyChatBotConsole.Assistant(response.Text);
    }
    catch (Exception ex)
    {
        MyChatBotConsole.Info($"Not reachable: {ex.Message}");
    }
}
