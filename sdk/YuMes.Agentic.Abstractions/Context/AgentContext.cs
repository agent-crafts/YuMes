namespace YuMes.Agentic.Context;

/// <summary>Contains host-supplied contextual data for a single agent execution.</summary>
public sealed record AgentContext
{
    /// <summary>Context items in the order supplied by the host.</summary>
    public IReadOnlyList<ContextItem> Items { get; init; } = [];
}
