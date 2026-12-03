// ─────────────────────────────────────────────────────────────────────────────
// Demo 05 · ChatOptions: temperature, max tokens, stop sequences
//
// New: a ChatOptions object to tune HOW the model answers.
//  - Temperature:      0 = predictable/boring, higher = more creative/random.
//  - MaxOutputTokens:  hard cap on the answer length (and on your bill).
//  - StopSequences:    the model stops as soon as it would write this text.
// ─────────────────────────────────────────────────────────────────────────────

using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;

DemoConsole.Header("Demo 05 · ChatOptions", "Same prompt, different settings: temperature, max output tokens and stop sequences.");

IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();

const string prompt = "Invent a name for a new coffee drink for developers. Answer with just the name.";

// 1. Temperature: run the same prompt 3x at each temperature.
foreach (var temperature in new[] { 0f, 1.2f })
{
    DemoConsole.Section($"Temperature {temperature}");
    var options = new ChatOptions { Temperature = temperature };
    for (var i = 1; i <= 3; i++)
    {
        var response = await client.GetResponseAsync(prompt, options);
        DemoConsole.Assistant($"#{i}: {response.Text.Trim()}");
    }
}
DemoConsole.Info("At 0 the answers are (nearly) identical. Higher means more variety — and more nonsense.");

// 2. MaxOutputTokens: the answer just gets cut off. FinishReason tells you why it stopped.
DemoConsole.Section("MaxOutputTokens = 20");
var limited = await client.GetResponseAsync(
    "Explain dependency injection in .NET in detail.",
    new ChatOptions { MaxOutputTokens = 20 });
DemoConsole.Assistant(limited.Text);
DemoConsole.Info($"FinishReason: {limited.FinishReason}  (Length = cut off, Stop = finished naturally)");

// 3. Stop sequences: stop generating as soon as "4." would be written.
DemoConsole.Section("StopSequences = [\"4.\"]");
var stopped = await client.GetResponseAsync(
    "List 10 popular coffee drinks as a numbered list (1. 2. 3. ...).",
    new ChatOptions { StopSequences = ["4."] });
DemoConsole.Assistant(stopped.Text);
DemoConsole.Info("Only three items: the model stopped right before writing '4.'.");
