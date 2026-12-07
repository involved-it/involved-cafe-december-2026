namespace MyToDoList.Application.Abstractions.Commands.GenerateToDoDescription;

/// <summary>Asks an AI model to write a description for a to-do, based on its title. Replies with that description.</summary>
/// <remarks>Nothing is saved: the description only ends up in the form, where the user can still change it.</remarks>
public record GenerateToDoDescriptionCommand : ICommandInterfaces<string>
{
    public required string Title { get; init; }
}
