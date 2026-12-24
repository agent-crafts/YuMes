using YuMes.Agentic.Context;
using YuMes.Agentic.Tools;

namespace YuMes.Agentic.Core;

/// <summary>Describes a single agent execution.</summary>
public sealed record AgentRunRequest
{
    /// <summary>Agent configuration and instructions.</summary>
    public required AgentDefinition Agent { get; init; }

    /// <summary>Current nonblank user input.</summary>
    public required string Input { get; init; }

    /// <summary>Optional previous conversation turns in chronological order.</summary>
    public IReadOnlyList<AgentConversationTurn>? History { get; init; }

    /// <summary>Optional host-supplied contextual data for this run.</summary>
    public AgentContext? Context { get; init; }

    /// <summary>Optional capabilities available for this run.</summary>
    public IReadOnlyList<ToolDefinition>? Tools { get; init; }

    /// <summary>Optional positive invocation limit overriding the configured default for this run.</summary>
    public int? MaxToolInvocations { get; init; }
}
