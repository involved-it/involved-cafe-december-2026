using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Abstractions.Commands.AddToDo;
using MyToDoList.Application.Abstractions.Commands.DeleteToDo;
using MyToDoList.Application.Abstractions.Commands.UpdateToDo;
using MyToDoList.Application.Abstractions.Queries.GetAllToDos;
using MyToDoList.Application.Abstractions.Queries.GetMyTodos;

namespace MyToDoList.Presentation.MCP.Tools;

/// <summary>
/// The to-do use cases, exposed as MCP tools.
/// </summary>
/// <remarks>
/// Just another presentation layer: every tool is a thin wrapper around a command or query that the Web API
/// and Blazor app already use. The descriptions are what the model reads to decide when and how to call a tool,
/// so they are written for the model, not for developers.
/// </remarks>
[McpServerToolType]
public sealed class ToDoTools
{
    private readonly IUseCaseDispatcher _dispatcher;

    public ToDoTools(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [McpServerTool(Name = "get_my_todos", Title = "Get my to-dos", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("""
        Lists the to-dos on the current user's own to-do list, in list order.
        Each to-do has a 'key' (a GUID), a 'title' and a 'description'.
        Call this first whenever you need the key of a to-do to update or delete it.
        """)]
    public async Task<IEnumerable<Application.Abstractions.Queries.GetMyTodos.ToDoDto>> GetMyToDos(
        CancellationToken cancellationToken)
        => await Run(() => _dispatcher.QueryAsync(new GetMyToDosQuery(), cancellationToken));

    [McpServerTool(Name = "get_all_todos", Title = "Get everybody's to-dos", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("""
        Lists the to-dos of all users, including the 'owner' of each to-do.
        This is read-only: to-dos of other users cannot be changed.
        Use get_my_todos instead when the user asks about their own list.
        """)]
    public async Task<IEnumerable<Application.Abstractions.Queries.GetAllToDos.ToDoDto>> GetAllToDos(
        CancellationToken cancellationToken)
        => await Run(() => _dispatcher.QueryAsync(new GetAllToDosQuery(), cancellationToken));

    [McpServerTool(Name = "add_todo", Title = "Add a to-do", Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("""
        Adds a new to-do at the end of the current user's to-do list.
        Calling this twice creates two to-dos. The new key is not returned: call get_my_todos if you need it.
        """)]
    public async Task<string> AddToDo(
        [Description("Short title of the to-do, e.g. 'Buy milk'.")] string title,
        [Description("Longer explanation of the to-do. Use an empty string if there is nothing to add.")] string description,
        CancellationToken cancellationToken)
    {
        await Run(() => _dispatcher.SendAsync(new AddToDoCommand { Title = title, Description = description }, cancellationToken));

        return $"Added to-do '{title}'.";
    }

    [McpServerTool(Name = "update_todo", Title = "Update a to-do", Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("""
        Replaces the title and description of one of the current user's to-dos.
        Both fields are overwritten, so pass the current value for a field that should stay the same.
        """)]
    public async Task<string> UpdateToDo(
        [Description("Key (GUID) of the to-do, as returned by get_my_todos.")] Guid key,
        [Description("New title of the to-do.")] string title,
        [Description("New description of the to-do.")] string description,
        CancellationToken cancellationToken)
    {
        await Run(() => _dispatcher.SendAsync(
            new UpdateToDoCommand { Key = key, Title = title, Description = description }, cancellationToken));

        return $"Updated to-do {key}.";
    }

    [McpServerTool(Name = "delete_todo", Title = "Delete a to-do", Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("""
        Permanently deletes one of the current user's to-dos. This cannot be undone,
        so make sure you have the right key (check with get_my_todos) before calling it.
        """)]
    public async Task<string> DeleteToDo(
        [Description("Key (GUID) of the to-do, as returned by get_my_todos.")] Guid key,
        CancellationToken cancellationToken)
    {
        await Run(() => _dispatcher.SendAsync(new DeleteToDoCommand { Key = key }, cancellationToken));

        return $"Deleted to-do {key}.";
    }

    /// <summary>
    /// Turns the business exceptions the model can do something about into <see cref="McpException"/>s.
    /// The SDK only passes the message of an <see cref="McpException"/> on to the model; for any other
    /// exception it returns a generic error, so internals never leak.
    /// </summary>
    private static async Task<T> Run<T>(Func<Task<T>> useCase)
    {
        try
        {
            return await useCase();
        }
        catch (Exception ex) when (ex is KeyNotFoundException or UnauthorizedAccessException)
        {
            throw new McpException(ex.Message, ex);
        }
    }

    private static Task Run(Func<Task> useCase) => Run(async () =>
    {
        await useCase();
        return true;
    });
}
