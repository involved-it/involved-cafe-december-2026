using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Business;
using MyToDoList.Infrastructure.EFC;
using MyToDoList.Infrastructure.Migrations;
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

var mcp = builder.Services
    .AddMcpServer()
    .WithTools<ToDoTools>();

if (builder.Environment.IsDevelopment())
{
    // Local: the MCP client (Rider, VS Code, Claude Desktop, ...) launches this process and talks over stdin/stdout.
    builder.Services.AddSqlLitePersistenceServices(builder.Configuration);
    builder.Services.AddScoped<IUserContext, ConfigurationUserContext>();
    mcp.WithStdioServerTransport();

    // stdio doesn't need Kestrel; a random local port avoids clashes when several clients launch the server.
    builder.WebHost.UseUrls("http://127.0.0.1:0");
}
else
{
    // Deployed: clients connect over Streamable HTTP. Stateless, so it scales out and every tool call
    // runs inside its own HTTP request (which is where HttpUserContext finds the user).
    builder.Services.AddSqlServerPersistenceServices(builder.Configuration);
    builder.Services.AddSqlServerMigrations(builder.Configuration);
    builder.Services.AddHttpContextAccessor();
    
    builder.Services.AddScoped<IUserContext, HttpUserContext>();
    mcp.WithHttpTransport(options => options.Stateless = true);
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // No migrations exist yet: create the schema on startup for local development.
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<ToDoDbContext>().Database.EnsureCreated();
}
else
{
    // Bring the SQL Server schema up to date before serving requests.
    app.Services.MigrateDatabase();

    app.MapMcp("/mcp");
}

await app.RunAsync();
