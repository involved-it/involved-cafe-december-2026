// ─────────────────────────────────────────────────────────────────────────────
// Demo 11 · Tools from an MCP server
//
// New: instead of writing tools in this app (demo 08), we borrow them from an
// MCP (Model Context Protocol) server — here: our own MyToDoList.Presentation.MCP.
// The same server works in Claude, VS Code, Rider, ... and now in our own app.
//
//   this app ──(stdio)──► MyToDoList MCP server ──► SQLite todos.db
//
// Run "dotnet build" on the solution first: we start the server with --no-build
// (any build output on stdout would corrupt the MCP protocol).
// ─────────────────────────────────────────────────────────────────────────────

using System.ClientModel;
using Demos.Shared;
using Microsoft.Extensions.AI;
using OpenAI;
using ModelContextProtocol.Client;

MyChatBotConsole.Header("Demo 11 · MCP tools", "The model manages your to-dos through the MyToDoList MCP server.");

var repositoryRoot = FindRepositoryRoot();

// 1. Start the MCP server as a child process — exactly like .mcp.json does for Claude Code.
var transport = new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "my-todos",
    Command = "dotnet",
    Arguments = ["run", "--project", "MyToDoList/Presentation/MyToDoList.Presentation.MCP", "--no-launch-profile", "--no-build"],
    WorkingDirectory = repositoryRoot,
    EnvironmentVariables = new Dictionary<string, string?>
    {
        ["DOTNET_ENVIRONMENT"] = "Development",
        ["ToDo__UserName"] = "InvolvedCafeDemo"   // the to-dos are created for this user
    }
});

MyChatBotConsole.Info("Starting the MCP server...");
await using McpClient mcp = await McpClient.CreateAsync(transport);

// 2. Ask the server which tools it offers. Each McpClientTool IS an AIFunction.
IList<McpClientTool> tools = await mcp.ListToolsAsync();
MyChatBotConsole.Info($"Connected to '{mcp.ServerInfo?.Name}'. Tools:");
foreach (var tool in tools)
{
    MyChatBotConsole.Info($"  • {tool.Name}: {tool.Description?.Split('\n')[0]}");
}

// 3. From here on it's demo 08 again: function invocation + tools in ChatOptions.
IChatClient client = new OpenAIClient(new ApiKeyCredential(AiConfig.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(AiConfig.Endpoint) })
    .GetChatClient(AiConfig.ChatModel)
    .AsIChatClient()
    .AsBuilder()
    .UseFunctionInvocation(configure: f => f.FunctionInvoker = async (context, cancellationToken) =>
    {
        // Hook to show which MCP tool the model calls.
        MyChatBotConsole.Info($"  🔧 {context.Function.Name}({string.Join(", ", context.Arguments.Select(a => $"{a.Key}: {a.Value}"))})");
        return await context.Function.InvokeAsync(context.Arguments, cancellationToken);
    })
    .Build();

var options = new ChatOptions { Tools = [.. tools] };

List<ChatMessage> history =
[
    new(ChatRole.System, $"""
        You are a helpful assistant that manages the user's to-do list using the available tools.
        Today is {DateTime.Now:dddd yyyy-MM-dd}. Keep answers short and use bullet lists for to-dos.
        """)
];

MyChatBotConsole.Info("\nTry: 'What's on my list?', 'Remind me to buy coffee beans before Friday', 'Rename the coffee beans one to \"Buy decaf beans\"', 'Delete the coffee beans one'\n");

while (MyChatBotConsole.Ask() is { } input)
{
    history.Add(new(ChatRole.User, input));
    var response = await client.GetResponseAsync(history, options);
    history.AddMessages(response);
    MyChatBotConsole.Assistant(response.Text);
}

static string FindRepositoryRoot()
{
    for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
    {
        if (directory.GetFiles("*.slnx").Length > 0 && Directory.Exists(Path.Combine(directory.FullName, "MyToDoList")))
        {
            return directory.FullName;
        }
    }
    throw new InvalidOperationException("Could not find the repository root (the folder with the .slnx and MyToDoList).");
}
