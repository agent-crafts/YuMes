using System.Text.Json;

namespace YuMes.Agentic.Context;

/// <summary>Prepares validated context as structured JSON data.</summary>
internal static class ContextComposer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    internal static string Compose(AgentContext? context, ContextOptions options)
    {
        ContextValidator.Validate(context, options);

        if (context is null || context.Items.Count == 0)
        {
            return string.Empty;
        }

        return JsonSerializer.Serialize(context.Items, SerializerOptions);
    }
}
