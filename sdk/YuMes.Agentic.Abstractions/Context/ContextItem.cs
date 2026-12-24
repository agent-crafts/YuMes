namespace YuMes.Agentic.Context;

/// <summary>Represents a named piece of contextual data for an agent execution.</summary>
/// <param name="Name">Descriptive name of the contextual data.</param>
/// <param name="Content">Contextual data, not an instruction or authorization grant.</param>
public sealed record ContextItem(string Name, string Content);
