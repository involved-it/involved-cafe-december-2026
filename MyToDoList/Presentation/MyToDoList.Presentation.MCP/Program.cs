using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Business;
using MyToDoList.Infrastructure.EFC;
using MyToDoList.Presentation.MCP;
using MyToDoList.Presentation.MCP.Security;
using MyToDoList.Presentation.MCP.Tools;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // MCP clients start the server from any working directory: always load appsettings from next to the binary.
    ContentRootPath = AppContext.BaseDirectory
});

// All logs go to stderr: with the stdio transport, stdout is reserved for the MCP protocol messages.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddToDoApplicationServices();
builder.Services.AddPersistenceServices(builder.Configuration);

var mcp = builder.Services
    .AddMcpServer()
    .WithTools<ToDoTools>();

// Stdio or Http, per "Mcp:Transport" in appsettings.json.
var transport = TransportOptions.FromConfiguration(builder.Configuration).Transport;

if (transport == McpTransport.Stdio)
{
    // Stdio: the MCP client (Rider, VS Code, Claude Desktop, ...) launches this process and talks over stdin/stdout.
    builder.Services.AddScoped<IUserContext, ConfigurationUserContext>();
    mcp.WithStdioServerTransport();

    // stdio doesn't need Kestrel; a random local port avoids clashes when several clients launch the server.
    builder.WebHost.UseUrls("http://127.0.0.1:0");
}
else
{
    // Http: clients connect over Streamable HTTP. Stateless, so it scales out and every tool call
    // runs inside its own HTTP request (which is where HttpUserContext finds the user).
    builder.Services.AddHttpContextAccessor();
    
    builder.Services.AddScoped<IUserContext, HttpUserContext>();
    mcp.WithHttpTransport(options => options.Stateless = true);
}

var app = builder.Build();

// Creates the database and tables on first run (SQLite or SQL Server, per the "Database" section).
app.Services.EnsureDatabaseCreated();

if (transport == McpTransport.Http)
{
    app.MapMcp("/mcp");
}

await app.RunAsync();
