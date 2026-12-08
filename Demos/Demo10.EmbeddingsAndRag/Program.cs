// ─────────────────────────────────────────────────────────────────────────────
// Demo 10 · Embeddings & RAG (Retrieval-Augmented Generation)
//
// New: IEmbeddingGenerator turns text into a vector (an array of floats) that captures
// its *meaning*. Texts about the same topic get vectors that point the same way,
// even when they share no words ("wifi" ≈ "internet connection").
//
// RAG = 1. embed your documents once
//       2. embed the question
//       3. find the most similar documents (cosine similarity)
//       4. paste those into the prompt and let the model answer from them
//
// The model knows nothing about our (made-up) café, so without RAG it can only guess.
// In production, step 1 + 3 is a vector database: Azure AI Search, Qdrant, Postgres pgvector, ...
// ─────────────────────────────────────────────────────────────────────────────

using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;

MyChatBotConsole.Header("Demo 10 · Embeddings & RAG", $"Answer questions from our own documents. Embedding model: {AiConfig.EmbeddingModel}");

// One OpenAIClient, two models: a chat model and an embedding model.
var openAI = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) });
IChatClient chat = openAI.GetChatClient(AiConfig.ChatModel).AsIChatClient();
IEmbeddingGenerator<string, Embedding<float>> embedder = openAI.GetEmbeddingClient(AiConfig.EmbeddingModel).AsIEmbeddingGenerator();

// Our "knowledge base". Facts the model cannot possibly know.
string[] documents =
[
    "The Involved Café takes place on a tuesday or thursday every three months, from 17:30 until 21:00.",
    "The wifi network at the Involved Café is called 'InvolvedGuests'. The code is on the whiteboard next to the coffee machine.",
    "Pizza is ordered at 17:30. Vegetarian and vegan options are never available; tell the organiser about allergies before 12:00.",
    "The December 2026 edition is about AI in .NET: Microsoft.Extensions.AI, MCP servers and running models locally.",
    "Parking is free in the underground garage; take ticket and ask at the reception for an exit card.",
    "The coffee machine is a 2019 Rancilio. Only the organiser is allowed to descale it.",
    "Slides and demo code of every session are shared on the internal Teams channel 'Involved Café' the day after."
];

// Step 1: embed all documents (one batch call). Normally you do this once and store the vectors.
MyChatBotConsole.Info($"Embedding {documents.Length} documents...");
GeneratedEmbeddings<Embedding<float>> documentEmbeddings;
try
{
    documentEmbeddings = await embedder.GenerateAsync(documents);
}
catch (System.ClientModel.ClientResultException ex) when (ex.Status == 404)
{
    MyChatBotConsole.WriteLine(ConsoleColor.Red,
        $"Embedding model '{AiConfig.EmbeddingModel}' not found. Deploy it in Azure AI Foundry first (or change EmbeddingModel in AiConfig.cs).");
    return;
}
var index = documents.Zip(documentEmbeddings, (text, embedding) => (Text: text, Vector: embedding.Vector)).ToList();
MyChatBotConsole.Info($"Each document is now a vector of {index[0].Vector.Length} numbers.\n");

MyChatBotConsole.Info("Try: 'Can I get online there?', 'When do we eat?', 'I'm vegan, is that a problem?', 'Where do I leave my car?'\n");

while (MyChatBotConsole.Ask() is { } question)
{
    // Step 2: embed the question.
    ReadOnlyMemory<float> questionVector = await embedder.GenerateVectorAsync(question);

    // Step 3: rank the documents by similarity to the question and keep the top 2.
    var topMatches = index
        .Select(doc => (doc.Text, Score: CosineSimilarity(questionVector.Span, doc.Vector.Span)))
        .OrderByDescending(match => match.Score)
        .Take(2)
        .ToList();

    foreach (var match in topMatches)
    {
        MyChatBotConsole.Info($"  📄 {match.Score:0.000}  {match.Text}");
    }

    // Step 4: ground the model in what we found.
    var context = string.Join("\n", topMatches.Select(m => $"- {m.Text}"));
    List<ChatMessage> messages =
    [
        new(ChatRole.System, $"""
            You answer questions about the Involved Café.
            Answer ONLY using the facts below. If the answer isn't in them, say you don't know.

            Facts:
            {context}
            """),
        new(ChatRole.User, question)
    ];

    MyChatBotConsole.Assistant((await chat.GetResponseAsync(messages)).Text);
}

// 1 = same direction (same meaning), 0 = unrelated. (System.Numerics.Tensors has a SIMD version of this.)
static float CosineSimilarity(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
{
    float dot = 0, lengthA = 0, lengthB = 0;
    for (var i = 0; i < a.Length; i++)
    {
        dot += a[i] * b[i];
        lengthA += a[i] * a[i];
        lengthB += b[i] * b[i];
    }
    return dot / (MathF.Sqrt(lengthA) * MathF.Sqrt(lengthB));
}
