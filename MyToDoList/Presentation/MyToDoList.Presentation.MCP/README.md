# MyToDoList MCP Server

Exposes the MyToDoList use cases to AI assistants through the [Model Context Protocol](https://modelcontextprotocol.io/).
It is just another presentation layer, next to the Web API and the Blazor app: every tool is a thin wrapper around
an existing command or query, dispatched through `IUseCaseDispatcher`.

## Tools

| Tool            | Use case            | Hints                    |
|-----------------|---------------------|--------------------------|
| `get_my_todos`  | `GetMyToDosQuery`   | read-only                |
| `get_all_todos` | `GetAllToDosQuery`  | read-only                |
| `add_todo`      | `AddToDoCommand`    | not destructive          |
| `update_todo`   | `UpdateToDoCommand` | destructive, idempotent  |
| `delete_todo`   | `DeleteToDoCommand` | destructive              |

## Transports

`Mcp:Transport` in appsettings picks the transport: `Stdio` in `appsettings.Development.json`, `Http` in
`appsettings.json`. Override it anywhere with the `Mcp__Transport` environment variable.

|               | `Stdio`                              | `Http`                                              |
|---------------|--------------------------------------|-----------------------------------------------------|
| Transport     | stdio (the client starts the server) | Streamable HTTP on `/mcp` (stateless)               |
| Current user  | OS user (`ToDo:UserName` overrides)  | Authenticated identity, else the `X-User` header    |

### Local (stdio)

Point your MCP client at the project. Use an **absolute** database path: the client starts the server from its own
working directory. Use the same `todos.db` as the Web API and Blazor app to see changes everywhere.

```json
{
  "servers": {
    "my-todos": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["run", "--project", "<ABSOLUTE PATH>/MyToDoList/Presentation/MyToDoList.Presentation.MCP", "--no-launch-profile", "--no-build"],
      "env": {
        "DOTNET_ENVIRONMENT": "Development",
        "Mcp__Transport": "Stdio",
        "Database__ConnectionString": "Data Source=<ABSOLUTE PATH>/todos.db"
      }
    }
  }
}
```

Build the solution first (e.g. in Rider). `--no-build` matters: when `dotnet run` builds, compiler warnings are
written to **stdout**, which corrupts the MCP protocol stream. It also makes the server start faster.
`--no-launch-profile` keeps `launchSettings.json` from overriding the `env` above.

The server acts as the logged-in OS user (`$USER` / `%USERNAME%`). Add `"ToDo__UserName": "<name>"` to `env` to act as someone else.

Claude Desktop / Claude Code use `"mcpServers"` instead of `"servers"`, and Claude Desktop leaves out `"type"`.

To poke at the tools without an AI client, use the MCP Inspector:

```bash
npx @modelcontextprotocol/inspector -e DOTNET_ENVIRONMENT=Development -e Mcp__Transport=Stdio -e "Database__ConnectionString=Data Source=<ABSOLUTE PATH>/todos.db" dotnet run --project . --no-launch-profile --no-build
```

### Deployed (HTTP)

Run with `Mcp__Transport=Http` (the default outside Development, and what the `http` launch profile sets, on
`http://localhost:5280/mcp`) and a `Database` section that points at a shared database (e.g. `Database__Provider=SqlServer` and `Database__ConnectionString=...`).
Clients connect by URL:

```json
{
  "servers": {
    "my-todos": {
      "type": "http",
      "url": "https://<host>/mcp",
      "headers": { "X-User": "<your name>" }
    }
  }
}
```

> The `X-User` header is a stand-in, exactly like in the Web API. Before exposing this publicly, add real
> authentication (e.g. Entra ID / OAuth, which the MCP spec supports); `HttpUserContext` already prefers the
> authenticated identity over the header.

## Errors

Business errors the model can act on (`KeyNotFoundException`, `UnauthorizedAccessException`) are rethrown as
`McpException`, so the model sees their message and can recover (e.g. by listing the to-dos again).
Any other exception only reaches the model as a generic error, so internals never leak.
