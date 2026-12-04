# Foundry Local — run a model inside your own app

[Foundry Local](https://learn.microsoft.com/azure/foundry-local/) is Microsoft's runtime for running models on your own machine.
Demo 01 uses its **C# SDK in process**: the NuGet package brings the native runtime along, downloads the model and runs it
inside the demo itself. No CLI, no Homebrew, no background service.

## 1. Add the package

```bash
dotnet add package Microsoft.AI.Foundry.Local
```

It includes the native runtime for Windows (x64/ARM64), macOS (Apple Silicon) and Linux.

## 2. Download, load and serve a model

```csharp
using Microsoft.AI.Foundry.Local;
using Microsoft.Extensions.Logging.Abstractions;

await FoundryLocalManager.CreateAsync(
    new Configuration { AppName = "involved-cafe", Web = new Configuration.WebService { Urls = "http://127.0.0.1:5273" } },
    NullLogger.Instance);

var catalog = await FoundryLocalManager.Instance.GetCatalogAsync();
var model = await catalog.GetModelAsync("qwen2.5-0.5b") ?? throw new InvalidOperationException("Model not found.");

await model.DownloadAsync(percent => Console.Write($"\r{percent:0}%"));   // only the first time
await model.LoadAsync();
await FoundryLocalManager.Instance.StartWebServiceAsync();                // OpenAI-compatible API, inside this process
```

## 3. Connect with IChatClient

The web service speaks the OpenAI API, so it's the same code as for Azure AI Foundry:

```csharp
IChatClient client = new OpenAIClient(new ApiKeyCredential("local"), new OpenAIClientOptions { Endpoint = new Uri("http://127.0.0.1:5273/v1") })
    .GetChatClient(model.Id)
    .AsIChatClient();
```

No real API key is needed locally, but the SDK requires one, hence `"local"`.
(The SDK also has its own `model.GetChatClientAsync()`, but that uses its own OpenAI types, not `IChatClient`.)

When you're done, `FoundryLocalManager.Instance.Dispose()` stops the web service and frees the memory.

## Models

`await catalog.ListModelsAsync()` lists them all (`model.Alias`, `model.Id`, `model.Info.FileSizeMb`, `model.Info.Task`). A few chat models:

| Alias | Size | Notes |
|---|---|---|
| `qwen3-0.6b` | 0.5 GB | smallest |
| `qwen2.5-0.5b` | 0.7 GB | used in demo 01 |
| `qwen2.5-1.5b` | 1.5 GB | noticeably better answers |
| `phi-4-mini` | 3.8 GB | Microsoft's own model |
| `qwen3-8b` | 6.1 GB | good, needs a decent machine |

Downloads are cached in `~/.<AppName>/cache` (here: `~/.involved-cafe`), so a different `AppName` means downloading again.

## Tips for a live demo

- Run the demo once **before** the session: the download and the first load into memory are slow.
- The SDK's own README sample uses `model.SelectedVariant.Info`, which doesn't exist (anymore). Use `model.Id` and `model.Info`.
- Port 5273 taken? Change `Urls` and the endpoint together.

## The Foundry Local CLI

There is also a standalone CLI (`foundry model run …`) that runs a background service.
As of December 2026 its downloads are broken: the Homebrew formula and `aka.ms/foundry-local-installer` point to the
`microsoft/Foundry-Local` GitHub repo, which returns 404. The SDK above doesn't depend on it.
