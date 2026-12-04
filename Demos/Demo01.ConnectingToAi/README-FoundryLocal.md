# Foundry Local — run a model on your own machine

[Foundry Local](https://aka.ms/foundry-local) is Microsoft's runtime for running models locally.
It exposes an **OpenAI-compatible endpoint**, so the same OpenAI SDK / `IChatClient` code from Azure AI Foundry works against it.

## 1. Install (once)

macOS:

```bash
brew tap microsoft/foundrylocal
```

```bash
brew install foundrylocal
```

Windows:

```bash
winget install Microsoft.FoundryLocal
```

## 2. Download and start a model

```bash
foundry model run phi-4-mini
```

The first run downloads the model (a few GB) and starts the Foundry Local service.
It opens a chat in the terminal; type `/exit` to leave it. The service keeps running in the background.

Other models: `foundry model list`.

## 3. Find the endpoint

Foundry Local picks its own port:

```bash
foundry service status
```

Look for `http://127.0.0.1:<port>/...`. The OpenAI-compatible API lives at `http://localhost:<port>/v1`.

## 4. Check the model id

Over the API, Foundry Local may expect the full model id instead of the alias `phi-4-mini`:

```bash
curl -s http://localhost:5273/v1/models
```

(Replace `5273` with your port.) If the `id` looks like `Phi-4-mini-instruct-generic-gpu`, use that.

## 5. Point the demo at it

In [`Program.cs`](Program.cs), block **2. Foundry Local**:

```csharp
IChatClient foundryLocal = new OpenAIClient(new ApiKeyCredential("local"), new OpenAIClientOptions { Endpoint = new Uri("http://localhost:<port>/v1") })
    .GetChatClient("<model id>")
    .AsIChatClient();
```

No real API key is needed locally, but the SDK requires one, hence `"local"`.

To run **every** demo against Foundry Local, set the same values in [`Demos.Shared/AiConfig.cs`](../Demos.Shared/AiConfig.cs) (`Endpoint` and `ChatModel`).

## Handy commands

| Command | What it does |
|---|---|
| `foundry model list` | Models you can download |
| `foundry cache list` | Models already downloaded |
| `foundry service status` | Is the service running, and on which port |
| `foundry service stop` | Stop the service (frees memory) |

## Tips for a live demo

- Run `foundry model run phi-4-mini` **before** the session: the download and the first load into memory are slow.
- `Connection refused (localhost:5273)` means the service isn't running, or runs on another port: check `foundry service status`.
- Small local models are fine for chat, but weaker at tool calling (demos 08, 11, 12).
