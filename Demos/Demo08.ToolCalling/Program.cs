// ─────────────────────────────────────────────────────────────────────────────
// Demo 08 · Tool calling (function calling)
//
// New: we give the model C# methods it may call. The model can't run code itself;
// it answers "please call GetMenu()" and the FunctionInvokingChatClient middleware
// runs the method, sends the result back, and repeats until the model has its answer.
//
//   you ──► model: "what's cheap and has no milk?"
//           model ──► "call GetMenu()"           ◄── we run it, send back JSON
//           model ──► "call PlaceOrder(...)"      ◄── we run it, send back the result
//           model ──► "Done! Your espresso is ordered."
// ─────────────────────────────────────────────────────────────────────────────

using System.ComponentModel;
using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;

MyChatBotConsole.Header("Demo 08 · Tool calling", "The model can call C# methods: read the menu, check the time, place orders.");

// .UseFunctionInvocation() adds the loop that actually executes the tool calls.
// Without it, you'd get a FunctionCallContent back and would have to run it yourself.
IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient()
    .AsBuilder()
    .UseFunctionInvocation()
    .Build();

var cafe = new Cafe();

var options = new ChatOptions
{
    // AIFunctionFactory reads the method signature + [Description] attributes into a JSON schema for the model.
    Tools =
    [
        AIFunctionFactory.Create(cafe.GetMenu),
        AIFunctionFactory.Create(cafe.GetCurrentTime),
        AIFunctionFactory.Create(cafe.PlaceOrder),
        AIFunctionFactory.Create(cafe.GetOrders)
    ]
};

List<ChatMessage> history =
[
    new(ChatRole.System, """
        You are Bean, the barista of the Involved Café. Use the tools to look up the menu and place orders.
        Never invent menu items or prices: always check the menu first. Keep answers short.
        """)
];

MyChatBotConsole.Info("Try: 'What's on the menu without milk?', 'Is the café still open?', 'Order two espressos for Sam', 'What has been ordered?'\n");

while (MyChatBotConsole.Ask() is { } input)
{
    history.Add(new(ChatRole.User, input));
    var response = await client.GetResponseAsync(history, options);
    history.AddMessages(response);   // includes the tool calls + results, so the model remembers them
    MyChatBotConsole.Assistant(response.Text);
}

// Plain C# class. Nothing AI-specific except the [Description]s, which help the model pick the right tool.
class Cafe
{
    private readonly List<string> _orders = [];

    private static readonly Dictionary<string, decimal> Menu = new()
    {
        ["Espresso"] = 2.20m,
        ["Americano"] = 2.60m,
        ["Flat white"] = 3.40m,
        ["Cappuccino"] = 3.20m,
        ["Hot chocolate"] = 3.00m,
        ["Chai latte"] = 3.60m,
        ["Debugger's double shot (2 espressos + 1 rubber duck)"] = 4.50m
    };

    [Description("Gets the café menu with prices in euro.")]
    public Dictionary<string, decimal> GetMenu()
    {
        MyChatBotConsole.Info("  🔧 GetMenu()");
        return Menu;
    }

    [Description("Gets the current local date and time. The café is open from 08:00 to 18:00.")]
    public string GetCurrentTime()
    {
        MyChatBotConsole.Info("  🔧 GetCurrentTime()");
        return DateTime.Now.ToString("dddd yyyy-MM-dd HH:mm");
    }

    [Description("Places an order for a drink from the menu. Returns a confirmation.")]
    public string PlaceOrder(
        [Description("Exact drink name from the menu.")] string drink,
        [Description("Number of drinks.")] int quantity,
        [Description("Name of the customer.")] string customerName)
    {
        MyChatBotConsole.Info($"  🔧 PlaceOrder(drink: {drink}, quantity: {quantity}, customerName: {customerName})");

        if (!Menu.TryGetValue(drink, out var price))
        {
            return $"Error: '{drink}' is not on the menu.";   // the model reads this and can correct itself
        }

        _orders.Add($"{quantity} x {drink} for {customerName}");
        return $"Order #{_orders.Count} placed: {quantity} x {drink} for {customerName}, total €{price * quantity:0.00}.";
    }

    [Description("Lists all orders placed so far.")]
    public List<string> GetOrders()
    {
        MyChatBotConsole.Info("  🔧 GetOrders()");
        return _orders;
    }
}
