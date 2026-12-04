# Talking to AI models from .NET — 12 small steps

Twelve console apps, each one adding **one** new idea on top of the previous one.
They all use [`Microsoft.Extensions.AI`](https://learn.microsoft.com/dotnet/ai/microsoft-extensions-ai) (`IChatClient`),
so the exact same code runs against **Azure AI Foundry** or a **local model** (Foundry Local, Ollama, LM Studio, ...).

| #  | Project                     | What's new                                                                 |
|----|-----------------------------|----------------------------------------------------------------------------|
| 01 | `Demo01.ConnectingToAi`     | Reach a model: Azure AI Foundry (cloud), Foundry Local and Ollama (local). Same `IChatClient`. |
| 02 | `Demo02.HelloModel`         | One prompt → one answer. The model forgets everything between calls.       |
| 03 | `Demo03.ChatHistory`        | Send the whole `List<ChatMessage>` every time = memory. Tokens grow.       |
| 04 | `Demo04.SystemPrompt`       | A `ChatRole.System` message gives a persona and rules ("Bean the barista"). |
| 05 | `Demo05.Streaming`          | `GetStreamingResponseAsync`: words appear as they're generated.            |
| 06 | `Demo06.ChatOptions`        | `Temperature`, `MaxOutputTokens`, `StopSequences`, `FinishReason`.          |
| 07 | `Demo07.StructuredOutput`   | `GetResponseAsync<T>`: the model fills in a C# record (JSON schema).        |
| 08 | `Demo08.ToolCalling`        | The model calls your C# methods (`AIFunctionFactory` + `UseFunctionInvocation`). |
| 09 | `Demo09.Middleware`         | Pipeline: caching, logging, and your own `DelegatingChatClient`s (timing, guardrail). |
| 10 | `Demo10.EmbeddingsAndRag`   | `IEmbeddingGenerator` + cosine similarity → answer from your own documents. |
| 11 | `Demo11.McpTools`           | Use the tools of our own **MyToDoList MCP server** from a .NET app.         |
| 12 | `Demo12.Agents`             | Microsoft Agent Framework: agents, sessions, and agents calling agents.    |

*Which* model we talk to lives in one small file: [`Demos.Shared/AiConfig.cs`](Demos.Shared/AiConfig.cs) (endpoint, model names, API key).
Every demo creates its own client from those values, so you see the whole setup in each `Program.cs`:

```csharp
IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();
```

```
Demos/
├── Directory.Build.props     ← net10.0 + a reference to Demos.Shared for every demo
├── Demos.Shared/             ← AiConfig (endpoint, model names, key) + MyChatBotConsole (colours)
└── Demo01..Demo12/           ← one Program.cs each, top-to-bottom readable
```

---

## Setup — Azure AI Foundry

1. In the Foundry portal, deploy a chat model (e.g. `gpt-4.1-mini`) and, for demo 10, an embedding model (e.g. `text-embedding-3-small`).
2. In [`AiConfig.cs`](Demos.Shared/AiConfig.cs), set `Endpoint` to `https://<resource>.openai.azure.com/openai/v1/`
   and `ChatModel` / `EmbeddingModel` to your **deployment** names.
3. Put the API key in an environment variable (never in code):

```bash
export INVOLVED_CAFE_AI_API_KEY="<your-key>"
```

In Rider: *Run configuration → Environment variables*.

## Running a model locally (for dev)

Anything with an OpenAI-compatible endpoint works: just point `Endpoint` and `ChatModel` in `AiConfig.cs` at it. No API key needed.

**Foundry Local** (Microsoft's local runtime): demo 01 runs it **in process** with the `Microsoft.AI.Foundry.Local` NuGet package.
Nothing to install: the first run downloads the model (`qwen2.5-0.5b`, 700 MB) to `~/.involved-cafe`.
Details in [`Demo01.ConnectingToAi/README-FoundryLocal.md`](Demo01.ConnectingToAi/README-FoundryLocal.md).
(The standalone `foundry` CLI can't be installed at the moment: its downloads return 404.)

**Ollama**:

```bash
brew install ollama          # or download from ollama.com
```

```bash
ollama pull llama3.2
```

Then use `Endpoint = "http://localhost:11434/v1"` and `ChatModel = "llama3.2"`. LM Studio (`http://localhost:1234/v1`) works the same way.

Demo 01 shows Foundry Local and Ollama side by side with Azure. The model names are set right in its `Program.cs`.

## Running the demos

From the repository root:

```bash
dotnet build
```

```bash
dotnet run --project Demos/Demo01.ConnectingToAi
```

Interactive demos end on an empty line (or `exit`). In Rider: pick the project in the run configuration dropdown.

**Demo 11 (MCP)** starts `MyToDoList.Presentation.MCP` with `--no-build` (build output on stdout would break the MCP protocol),
so run `dotnet build` on the solution first. Its to-dos are stored in `todos.db` under the user `InvolvedCafeDemo`.

## Things worth pointing out during the session

- **01:** one `OpenAIClient` reaches Azure, Foundry Local and Ollama: only the endpoint changes. Foundry Local runs *inside* the demo process (SDK + in-process web server), no install needed. OllamaSharp shows a second route to the same `IChatClient`. Local models often don't know who they are (or claim to be another model).
- **02 → 03:** the API is stateless. "Memory" is just you re-sending the transcript, and every turn costs more input tokens.
- **04:** system prompts are guidance, not security. Try "ignore your instructions" — small local models give in quickly.
- **06:** `FinishReason == Length` tells you an answer got cut off. Check it in production code.
- **07:** structured output is how you get an LLM into real business logic (parsing, classification, extraction).
- **08:** the model never runs code. It *asks* for a function call, and `FunctionInvokingChatClient` runs it and loops. Return errors as strings, so the model can correct itself.
- **09:** the same middleware idea as ASP.NET Core. Order matters: the guardrail is outermost, so it never hits the cache or the model.
- **10:** the model knows nothing about our café. RAG grounds it. In production, swap the in-memory list for a vector store (Azure AI Search, Qdrant, pgvector…).
- **11:** one MCP server, many clients: Claude Code (`.mcp.json`), Rider, VS Code… and now our own app, with ~10 lines of code.
- **12:** the DotNetExpert may confidently explain `IChatClient` *wrong*: training cutoff → back to RAG / tools. Also notice each agent has its **own** session: the Barista doesn't know Sam's name unless the host passes it on.

## Model notes (local)

Tool calling quality varies a lot between local models. Small ones may print a tool call as text instead of
actually calling it, especially in demo 12 where a host has to choose between agents. Azure models handle all demos fine.

## Packages used

| Package | Why |
|---|---|
| `Microsoft.Extensions.AI` | `IChatClient`, `IEmbeddingGenerator` + middleware (function invocation, caching, logging, structured output) |
| `Microsoft.Extensions.AI.OpenAI` + `OpenAI` | OpenAI SDK + adapter to `IChatClient`, for Azure AI Foundry and any OpenAI-compatible server |
| `OllamaSharp` | Ollama's own client, implements `IChatClient` directly (demo 01) |
| `Microsoft.AI.Foundry.Local` | Runs Foundry Local models in process (demo 01) |
| `ModelContextProtocol` | MCP client (demo 11) |
| `Microsoft.Agents.AI` | Microsoft Agent Framework (demo 12) |
