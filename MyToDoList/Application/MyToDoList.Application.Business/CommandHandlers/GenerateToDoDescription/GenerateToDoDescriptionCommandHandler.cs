using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Abstractions.Ai;
using MyToDoList.Application.Abstractions.Commands.GenerateToDoDescription;
using MyToDoList.Application.Business.Decorators;

namespace MyToDoList.Application.Business.CommandHandlers.GenerateToDoDescription;

[NonTransactional]
public class GenerateToDoDescriptionCommandHandler : ICommandHandler<GenerateToDoDescriptionCommand, string>
{
    // Same limit as the description field in the forms and the Web API.
    private const int MaxDescriptionLength = 2000;

    private readonly IToDoDescriptionGenerator _generator;

    public GenerateToDoDescriptionCommandHandler(IToDoDescriptionGenerator generator)
    {
        _generator = generator;
    }

    public async Task<string> HandleAsync(GenerateToDoDescriptionCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Title))
            throw new ArgumentException("Fill in a title first: the description is generated from it.", nameof(command));

        var description = (await _generator.GenerateDescriptionAsync(command.Title.Trim(), cancellationToken)).Trim();

        return description.Length <= MaxDescriptionLength ? description : description[..MaxDescriptionLength];
    }
}
