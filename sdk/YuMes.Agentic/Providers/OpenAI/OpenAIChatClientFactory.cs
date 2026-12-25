using Microsoft.Extensions.AI;
using OpenAI;

namespace YuMes.Agentic.Providers.OpenAI;

/// <summary>Creates OpenAI chat clients backed by the Responses API.</summary>
internal sealed class OpenAIChatClientFactory(string? apiKey, string? defaultModel) : IChatClientFactory
{
    public IChatClient Create(string? model = null)
    {
        var selectedModel = ResolveModel(model, defaultModel);

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("OpenAI API key is not configured.");
        }

        var client = new OpenAIClient(apiKey);

        // The pinned SDK marks the Responses adapter as experimental.
#pragma warning disable OPENAI001
        return client.GetResponsesClient().AsIChatClient(selectedModel);
#pragma warning restore OPENAI001
    }

    internal static string ResolveModel(string? model, string? defaultModel)
    {
        var selectedModel = string.IsNullOrWhiteSpace(model)
            ? defaultModel
            : model;

        if (string.IsNullOrWhiteSpace(selectedModel))
        {
            throw new InvalidOperationException("OpenAI model is not configured.");
        }

        if (selectedModel.Any(char.IsControl))
        {
            throw new InvalidOperationException("OpenAI model identifier is invalid.");
        }

        return selectedModel.Trim();
    }
}
