namespace Demos.Shared;

/// <summary>
/// Which model we talk to. Every demo creates its own client from these values.
/// Azure AI Foundry and local runtimes (Foundry Local, Ollama, LM Studio, ...) all expose an
/// OpenAI-compatible endpoint, so only these values change, not the code.
/// </summary>
public static class AiConfig
{
    // Azure AI Foundry: https://<resource>.openai.azure.com/openai/v1/  (or https://<resource>.services.ai.azure.com/openai/v1/)
    // Foundry Local:    http://localhost:<port>/v1                       (foundry service status shows the port)
    // Ollama:           http://localhost:11434/v1
    public const string Endpoint = "https://aif-involved-cafe.openai.azure.com/openai/v1";

    // On Azure these are your *deployment* names.
    public const string ChatModel = "gpt-4.1-mini";
    public const string EmbeddingModel = "text-embedding-3-small";

    // Never put the key in code: set the INVOLVED_CAFE_AI_API_KEY environment variable (Rider: run configuration → Environment variables).
    // Local servers don't check the key, but the SDK needs one, hence the "local" fallback.
    public static string ApiKey => Environment.GetEnvironmentVariable("INVOLVED_CAFE_AI_API_KEY") ?? "local";
}
