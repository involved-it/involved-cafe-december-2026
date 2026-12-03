# Talking to AI models from .NET — 11 small steps

Eleven console apps, each one adding **one** new idea on top of the previous one.
They all use [`Microsoft.Extensions.AI`](https://learn.microsoft.com/dotnet/ai/microsoft-extensions-ai) (`IChatClient`),
so the exact same code runs against **Azure AI Foundry** or a **local model** (Foundry Local, LM Studio, ...).

| #  | Project                     | What's new                                                                 |
|----|-----------------------------|----------------------------------------------------------------------------|
| 01 | `Demo01.HelloModel`         | One prompt → one answer. The model forgets everything between calls.       |
| 02 | `Demo02.ChatHistory`        | Send the whole `List<ChatMessage>` every time = memory. Tokens grow.       |
| 03 | `Demo03.SystemPrompt`       | A `ChatRole.System` message gives a persona and rules ("Bean the barista"). |
| 04 | `Demo04.Streaming`          | `GetStreamingResponseAsync`: words appear as they're generated.            |
| 05 | `Demo05.ChatOptions`        | `Temperature`, `MaxOutputTokens`, `StopSequences`, `FinishReason`.          |
| 06 | `Demo06.StructuredOutput`   | `GetResponseAsync<T>`: the model fills in a C# record (JSON schema).        |
| 07 | `Demo07.ToolCalling`        | The model calls your C# methods (`AIFunctionFactory` + `UseFunctionInvocation`). |
| 08 | `Demo08.Middleware`         | Pipeline: caching, logging, and your own `DelegatingChatClient`s (timing, guardrail). |
| 09 | `Demo09.EmbeddingsAndRag`   | `IEmbeddingGenerator` + cosine similarity → answer from your own documents. |
| 10 | `Demo10.McpTools`           | Use the tools of our own **MyToDoList MCP server** from a .NET app.         |
| 11 | `Demo11.Agents`             | Microsoft Agent Framework: agents, sessions, and agents calling agents.    |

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
├── Demos.Shared/             ← AiConfig (endpoint, model names, key) + DemoConsole (colours)
└── Demo01..Demo11/           ← one Program.cs each, top-to-bottom readable
```

---

## Setup — Azure AI Foundry

1. In the Foundry portal, deploy a chat model (e.g. `gpt-4.1-mini`) and, for demo 09, an embedding model (e.g. `text-embedding-3-small`).
2. In [`AiConfig.cs`](Demos.Shared/AiConfig.cs), set `Endpoint` to `https://<resource>.openai.azure.com/openai/v1/`
   and `ChatModel` / `EmbeddingModel` to your **deployment** names.
3. Put the API key in an environment variable (never in code):

```bash
export AI_API_KEY="<your-key>"
```

In Rider: *Run configuration → Environment variables*.

## Running a model locally (for dev)

Anything with an OpenAI-compatible endpoint works: just point `Endpoint` and `ChatModel` in `AiConfig.cs` at it. No API key needed.

**Foundry Local** (Microsoft's local runtime):

```bash
brew tap microsoft/foundrylocal && brew install foundrylocal   # Windows: winget install Microsoft.FoundryLocal
```

```bash
foundry model run phi-4-mini
```

```bash
foundry service status      # shows the port, e.g. http://localhost:5273
```

Then use `Endpoint = "http://localhost:5273/v1"` and `ChatModel = "phi-4-mini"` (the id from `foundry model list`).
LM Studio (`http://localhost:1234/v1`) works the same way.

## Running the demos

From the repository root:

```bash
dotnet build
```

```bash
dotnet run --project Demos/Demo01.HelloModel
```

Interactive demos end on an empty line (or `exit`). In Rider: pick the project in the run configuration dropdown.

**Demo 10 (MCP)** starts `MyToDoList.Presentation.MCP` with `--no-build` (build output on stdout would break the MCP protocol),
so run `dotnet build` on the solution first. Its to-dos are stored in `todos.db` under the user `InvolvedCafeDemo`.

## Things worth pointing out during the session

- **01 → 02:** the API is stateless. "Memory" is just you re-sending the transcript, and every turn costs more input tokens.
- **03:** system prompts are guidance, not security. Try "ignore your instructions" — small local models give in quickly.
- **05:** `FinishReason == Length` tells you an answer got cut off. Check it in production code.
- **06:** structured output is how you get an LLM into real business logic (parsing, classification, extraction).
- **07:** the model never runs code. It *asks* for a function call, and `FunctionInvokingChatClient` runs it and loops. Return errors as strings, so the model can correct itself.
- **08:** the same middleware idea as ASP.NET Core. Order matters: the guardrail is outermost, so it never hits the cache or the model.
- **09:** the model knows nothing about our café. RAG grounds it. In production, swap the in-memory list for a vector store (Azure AI Search, Qdrant, pgvector…).
- **10:** one MCP server, many clients: Claude Code (`.mcp.json`), Rider, VS Code… and now our own app, with ~10 lines of code.
- **11:** the DotNetExpert may confidently explain `IChatClient` *wrong*: training cutoff → back to RAG / tools. Also notice each agent has its **own** session: the Barista doesn't know Sam's name unless the host passes it on.

## Model notes (local)

Tool calling quality varies a lot between local models. Small ones may print a tool call as text instead of
actually calling it, especially in demo 11 where a host has to choose between agents. Azure models handle all demos fine.

## Packages used

| Package | Why |
|---|---|
| `Microsoft.Extensions.AI` | `IChatClient`, `IEmbeddingGenerator` + middleware (function invocation, caching, logging, structured output) |
| `Microsoft.Extensions.AI.OpenAI` + `OpenAI` | OpenAI SDK + adapter to `IChatClient`, for Azure AI Foundry and any OpenAI-compatible server |
| `ModelContextProtocol` | MCP client (demo 10) |
| `Microsoft.Agents.AI` | Microsoft Agent Framework (demo 11) |
