using System.ClientModel;
using Microsoft.AI.Foundry.Local;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MyToDoList.Application.Abstractions.Ai;
using OpenAI;

namespace MyToDoList.Infrastructure.Foundry;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the AI features. Which model they use is set by "Foundry:Provider" in appsettings.json:
    /// Local runs a small model inside this process with Foundry Local (no Azure, no key, no costs),
    /// Azure uses a model deployed in Azure AI Foundry ("Foundry:Azure" section).
    /// </summary>
    /// <remarks>Async because with Local the model is downloaded (first run only) and loaded first.</remarks>
    public static async Task<IServiceCollection> AddFoundryServicesAsync(this IServiceCollection services,
        IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var foundry = FoundryOptions.FromConfiguration(configuration);

        IChatClient chatClient;

        switch (foundry.Provider)
        {
            case FoundryProvider.Local:
                var local = FoundryLocalOptions.FromConfiguration(configuration);
                var modelId = await StartFoundryLocalAsync(local, cancellationToken);

                // Foundry Local's web server speaks the OpenAI API. It doesn't check the key, but the SDK needs one.
                chatClient = CreateOpenAiChatClient($"{local.Url}/v1", "local", modelId);
                break;
            case FoundryProvider.Azure:
                var azure = AzureFoundryOptions.FromConfiguration(configuration);

                chatClient = CreateOpenAiChatClient(azure.Endpoint, azure.ApiKey, azure.Deployment);
                break;
            default:
                throw new InvalidOperationException($"Unsupported Foundry provider '{foundry.Provider}'.");
        }

        services.AddChatClient(chatClient);

        services.AddSingleton<IToDoDescriptionGenerator, AgentToDoDescriptionGenerator>();

        // The chatbot: an agent that manages the to-dos through the MyToDoList MCP server.
        services.AddSingleton(ToDoMcpOptions.FromConfiguration(configuration));
        services.AddSingleton<ToDoMcpClientFactory>();
        services.AddSingleton<IToDoAssistant, AgentToDoAssistant>();

        return services;
    }

    // Azure AI Foundry and Foundry Local: the same client, only the endpoint, key and model differ.
    private static IChatClient CreateOpenAiChatClient(string endpoint, string apiKey, string model) =>
        new OpenAIClient(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = new Uri(endpoint) })
            .GetChatClient(model)
            .AsIChatClient();

    /// <summary>
    /// Downloads (first run only) and loads the model, and serves it on an OpenAI-compatible web server inside this
    /// process. It stops when the process stops. Returns the model's full id, which the web server expects.
    /// </summary>
    private static async Task<string> StartFoundryLocalAsync(FoundryLocalOptions options, CancellationToken cancellationToken)
    {
        await FoundryLocalManager.CreateAsync(
            new Configuration { AppName = options.AppName, Web = new Configuration.WebService { Urls = options.Url } },
            NullLogger.Instance, cancellationToken);

        var catalog = await FoundryLocalManager.Instance.GetCatalogAsync(cancellationToken);
        var model = await catalog.GetModelAsync(options.Model, cancellationToken)
            ?? throw new InvalidOperationException($"Model '{options.Model}' was not found in the Foundry Local catalog.");

        await model.DownloadAsync(percent => Console.Write($"\rFoundry Local: downloading {model.Id} {percent:0}%   "),
            cancellationToken);
        Console.WriteLine();

        await model.LoadAsync(cancellationToken);
        await FoundryLocalManager.Instance.StartWebServiceAsync(cancellationToken);

        return model.Id;
    }
}
