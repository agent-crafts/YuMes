namespace YuMes.Agentic.Core;

/// <summary>Indicates that middleware explicitly stopped an agent execution.</summary>
public sealed class AgentExecutionAbortedException : Exception
{
    /// <summary>Creates an abort failure while preserving the underlying exception.</summary>
    public AgentExecutionAbortedException(Exception innerException)
        : base("Agent execution was stopped by middleware.", innerException)
    {
    }
}
