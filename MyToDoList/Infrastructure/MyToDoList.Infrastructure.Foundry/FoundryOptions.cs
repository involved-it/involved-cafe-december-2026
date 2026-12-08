using Microsoft.Extensions.Configuration;

namespace MyToDoList.Infrastructure.Foundry;

public enum FoundryProvider
{
    /// <summary>Foundry Local: a small model inside this process. No Azure, no key, no costs.</summary>
    Local,

    /// <summary>Azure AI Foundry: a model deployed in Azure ("Foundry:Azure" section).</summary>
    Azure
}

/// <summary>The "Foundry" section of appsettings.json: which model the AI features use.</summary>
public sealed class FoundryOptions
{
    public const string SectionName = "Foundry";

    public FoundryProvider Provider { get; init; }

    public static FoundryOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        var provider = section[nameof(Provider)];
        if (!Enum.TryParse<FoundryProvider>(provider, ignoreCase: true, out var parsedProvider))
            throw new InvalidOperationException(
                $"'{SectionName}:{nameof(Provider)}' must be one of: {string.Join(", ", Enum.GetNames<FoundryProvider>())} (was '{provider}').");

        return new FoundryOptions { Provider = parsedProvider };
    }
}

/// <summary>"Foundry:Azure" in appsettings.json: the Azure AI Foundry deployment, used when "Foundry:Provider" is Azure.</summary>
public sealed class AzureFoundryOptions
{
    public const string SectionName = "Foundry:Azure";

    /// <summary>https://&lt;resource&gt;.openai.azure.com/openai/v1 (or https://&lt;resource&gt;.services.ai.azure.com/openai/v1)</summary>
    public string Endpoint { get; init; } = string.Empty;

    /// <summary>The name of the model *deployment* in Azure AI Foundry, e.g. gpt-4.1-mini.</summary>
    public string Deployment { get; init; } = string.Empty;

    /// <summary>Never in appsettings.json: set the Foundry__Azure__ApiKey environment variable (or an app setting in Azure).</summary>
    public string ApiKey { get; init; } = string.Empty;

    public static AzureFoundryOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        return new AzureFoundryOptions
        {
            Endpoint = Required(section, nameof(Endpoint)),
            Deployment = Required(section, nameof(Deployment)),
            ApiKey = Required(section, nameof(ApiKey))
        };
    }

    private static string Required(IConfigurationSection section, string key) =>
        section[key] is { } value && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException(
                $"'{section.Path}:{key}' is not configured (as an environment variable: {section.Path.Replace(":", "__")}__{key}).");
}

/// <summary>"Foundry:Local" in appsettings.json: the model Foundry Local runs inside this process, used when "Foundry:Provider" is Local.</summary>
public sealed class FoundryLocalOptions
{
    public const string SectionName = "Foundry:Local";

    /// <summary>A model alias from the Foundry Local catalog. qwen2.5-0.5b is small (700 MB); phi-4-mini (3.8 GB) writes better.</summary>
    public string Model { get; init; } = "qwen2.5-0.5b";

    /// <summary>Where Foundry Local serves its OpenAI-compatible API, inside this process.</summary>
    public string Url { get; init; } = "http://127.0.0.1:5274";

    /// <summary>Models are cached in ~/.{AppName}, so they are downloaded only once (shared with the demos when it's the same name).</summary>
    public string AppName { get; init; } = "involved-cafe";

    public static FoundryLocalOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        var defaults = new FoundryLocalOptions();

        return new FoundryLocalOptions
        {
            Model = section[nameof(Model)] ?? defaults.Model,
            Url = (section[nameof(Url)] ?? defaults.Url).TrimEnd('/'),
            AppName = section[nameof(AppName)] ?? defaults.AppName
        };
    }
}
