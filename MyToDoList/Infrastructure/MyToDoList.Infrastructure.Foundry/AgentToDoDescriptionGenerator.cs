using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using MyToDoList.Application.Abstractions.Ai;

namespace MyToDoList.Infrastructure.Foundry;

/// <summary>Writes to-do descriptions with a Microsoft Agent Framework agent.</summary>
/// <remarks>
/// The agent doesn't know (or care) which model it talks to: that's the <see cref="IChatClient"/> it gets from DI,
/// Foundry Local or Azure AI Foundry, per "Foundry:Provider" in appsettings.json (see <see cref="ServiceCollectionExtensions"/>).
/// </remarks>
internal sealed class AgentToDoDescriptionGenerator : IToDoDescriptionGenerator
{
    private readonly AIAgent _agent;

    public AgentToDoDescriptionGenerator(IChatClient chatClient)
    {
        _agent = chatClient.AsAIAgent(
            name: "ToDoDescriptionWriter",
            description: "Writes a short description for a to-do, based on its title.",
            instructions: """
                You write the description of an item on someone's to-do list, based on its title.
                - 1 to 3 short sentences: what needs to be done and, if useful, a practical tip or first step.
                - Write in the same language as the title.
                - Reply with the description only: no title, no quotes, no labels like "Description:", no markdown.
                - Don't invent facts like dates, names or places that aren't in the title.
                """);
    }

    public async Task<string> GenerateDescriptionAsync(string title, CancellationToken cancellationToken)
    {
        // No session: every description stands on its own, the agent doesn't need to remember earlier titles.
        AgentResponse response = await _agent.RunAsync($"Title: {title}", cancellationToken: cancellationToken);

        // Small local models sometimes wrap their answer in quotes anyway.
        return response.Text.Trim().Trim('"', '\'', '“', '”');
    }
}
