// ─────────────────────────────────────────────────────────────────────────────
// Demo 01 · Connecting to an AI model
//
// Everything in these demos talks to an IChatClient (Microsoft.Extensions.AI).
// Here are a few ways to get one: in the cloud (Azure AI Foundry) or on your own
// machine (Foundry Local, Ollama). After that, the code that uses it is identical.
// ─────────────────────────────────────────────────────────────────────────────

using System.ClientModel;
using Demos.Shared;
using Microsoft.AI.Foundry.Local;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using OllamaSharp;
using OpenAI;

MyChatBotConsole.Header("Demo 01 · Connecting to an AI", "Several ways to get an IChatClient. The code that uses it stays the same.");

// 1. Azure AI Foundry (cloud): OpenAI SDK + endpoint, deployment name and API key.
//    This is the client demos 02-12 use (values in Demos.Shared/AiConfig.cs).
IChatClient azure = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();

// 2. Foundry Local, in process: the Microsoft.AI.Foundry.Local SDK downloads the model and runs it
//    inside THIS app. No CLI, no separate service. It starts a small OpenAI-compatible web server
//    in our own process, so we connect with the same OpenAI SDK again.
IChatClient? foundryLocal = null;
try
{
    await FoundryLocalManager.CreateAsync(
        new Configuration { AppName = "involved-cafe", Web = new Configuration.WebService { Urls = "http://127.0.0.1:5273" } },
        NullLogger.Instance);   // models are cached in ~/.involved-cafe

    var catalog = await FoundryLocalManager.Instance.GetCatalogAsync();
    var model = await catalog.GetModelAsync("qwen2.5-0.5b")   // 700 MB; try "phi-4-mini" (3.8 GB) for Microsoft's own model
        ?? throw new InvalidOperationException("Model not found in the Foundry Local catalog.");

    await model.DownloadAsync(percent => Console.Write($"\rFoundry Local: downloading {model.Id} {percent:0}%   "));   // only the first time
    Console.WriteLine();
    await model.LoadAsync();
    await FoundryLocalManager.Instance.StartWebServiceAsync();

    foundryLocal = new OpenAIClient(new ApiKeyCredential("local"), new OpenAIClientOptions { Endpoint = new Uri("http://127.0.0.1:5273/v1") })
        .GetChatClient(model.Id)
        .AsIChatClient();
}
catch (Exception ex)
{
    MyChatBotConsole.Info($"Foundry Local could not start: {ex.Message}");
}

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
    if (client is null)
    {
        MyChatBotConsole.Info("Not available.");
        continue;
    }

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

// Stops Foundry Local's web server and frees the model's memory.
if (FoundryLocalManager.IsInitialized)
{
    FoundryLocalManager.Instance.Dispose();
}
