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

Like the database (SQLite locally, SQL Server elsewhere), the transport depends on the environment:

|               | Development                          | Other environments                                  |
|---------------|--------------------------------------|-----------------------------------------------------|
| Transport     | stdio (the client starts the server) | Streamable HTTP on `/mcp` (stateless)               |
| Database      | SQLite                               | SQL Server                                          |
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
        "ConnectionStrings__Database": "Data Source=<ABSOLUTE PATH>/todos.db"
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
npx @modelcontextprotocol/inspector -e DOTNET_ENVIRONMENT=Development -e "ConnectionStrings__Database=Data Source=<ABSOLUTE PATH>/todos.db" dotnet run --project . --no-launch-profile --no-build
```

### Deployed (HTTP)

Run in any non-Development environment (`ASPNETCORE_ENVIRONMENT`) with a SQL Server `ConnectionStrings:Database`.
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
