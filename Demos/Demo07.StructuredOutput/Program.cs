// ─────────────────────────────────────────────────────────────────────────────
// Demo 07 · Structured output
//
// New: GetResponseAsync<T>. Instead of free text, the model must return JSON that
// matches the schema of a C# type — and you get a typed object back.
// This is how you plug an LLM into real code: parse orders, classify tickets, extract data, ...
// ─────────────────────────────────────────────────────────────────────────────

using System.ComponentModel;
using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;

MyChatBotConsole.Header("Demo 07 · Structured output", "The model fills in a C# record instead of writing prose.");

IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient();

string[] messages =
[
    "Hiya, can I get two large oat flat whites and a small black coffee? Name's Sam. Oh, and one of them extra hot please.",
    "uhh 1 medium cappuccino to go, for Alex",
    "Is the café open on Sundays?"
];

foreach (var message in messages)
{
    MyChatBotConsole.Section("Customer message");
    MyChatBotConsole.User(message);

    // The JSON schema of CoffeeOrder (incl. the [Description]s) is sent along with the request.
    ChatResponse<CoffeeOrder> response = await client.GetResponseAsync<CoffeeOrder>(
        $"Extract the coffee order from this customer message: {message}");

    if (!response.TryGetResult(out var order))
    {
        MyChatBotConsole.Info($"Could not parse an order. Raw answer: {response.Text}");
        continue;
    }

    if (!order.IsOrder)
    {
        MyChatBotConsole.Info("→ Not an order.");
        continue;
    }

    // A real, typed object: loop over it, store it, send it to the kitchen, ...
    MyChatBotConsole.Info($"→ Order for {order.CustomerName ?? "(unknown)"}:");
    foreach (var item in order.Items)
    {
        var milk = item.Milk is null ? "" : $" with {item.Milk} milk";
        var notes = string.IsNullOrEmpty(item.Notes) ? "" : $" ({item.Notes})";
        MyChatBotConsole.Info($"   {item.Quantity} x {item.Size} {item.Drink}{milk}{notes}");
    }
}

[Description("A coffee order taken at the café counter.")]
record CoffeeOrder(
    [property: Description("False if the message is not an order at all (e.g. a question).")] bool IsOrder,
    string? CustomerName,
    List<OrderLine> Items);

record OrderLine(
    string Drink,
    int Quantity,
    Size Size,
    [property: Description("Type of milk, or null if none was mentioned.")] string? Milk,
    [property: Description("Any special requests, e.g. 'extra hot', 'to go'.")] string? Notes);

enum Size { Small, Medium, Large }
