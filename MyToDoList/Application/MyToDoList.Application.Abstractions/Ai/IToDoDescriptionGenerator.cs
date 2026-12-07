namespace MyToDoList.Application.Abstractions.Ai;

/// <summary>Writes a description for a to-do, based on its title (implemented with an AI model in the infrastructure layer).</summary>
public interface IToDoDescriptionGenerator
{
    Task<string> GenerateDescriptionAsync(string title, CancellationToken cancellationToken);
}
