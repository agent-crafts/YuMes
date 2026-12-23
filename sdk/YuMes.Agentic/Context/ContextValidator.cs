namespace YuMes.Agentic.Context;

/// <summary>Validates the shape and size of host-supplied context.</summary>
internal static class ContextValidator
{
    private const int MaxItems = 32;
    private const int MaxNameLength = 128;
    private const int MaxContentLength = 8_000;
    private const int MaxTotalLength = 32_000;

    internal static void Validate(AgentContext? context)
    {
        if (context is null)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(context.Items);

        if (context.Items.Count > MaxItems)
        {
            throw new ArgumentException("Context contains too many items.", nameof(context));
        }

        var totalLength = 0;

        foreach (var item in context.Items)
        {
            if (item is null ||
                string.IsNullOrWhiteSpace(item.Name) ||
                string.IsNullOrWhiteSpace(item.Content))
            {
                throw new ArgumentException("Context items require a name and content.", nameof(context));
            }

            if (item.Name.Length > MaxNameLength || item.Content.Length > MaxContentLength)
            {
                throw new ArgumentException("Context item exceeds the allowed length.", nameof(context));
            }

            totalLength += item.Name.Length + item.Content.Length;

            if (totalLength > MaxTotalLength)
            {
                throw new ArgumentException("Context exceeds the total allowed length.", nameof(context));
            }
        }
    }
}
