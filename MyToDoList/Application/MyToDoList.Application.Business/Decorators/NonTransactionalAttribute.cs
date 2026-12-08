namespace MyToDoList.Application.Business.Decorators;

/// <summary>
/// Marks a command handler that doesn't touch the database, so it is not wrapped in a <see cref="TransactionalCommandHandler{TCommand}"/>.
/// </summary>
/// <remarks>
/// For example a handler that calls an AI model: that can take seconds, and a database transaction kept open for that long
/// blocks other writers (SQLite locks the whole database for a write transaction).
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class NonTransactionalAttribute : Attribute;
