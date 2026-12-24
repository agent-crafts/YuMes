namespace YuMes.Agentic.Core;

/// <summary>Identifies why a model response could not be converted to the requested structured type.</summary>
public enum StructuredOutputFailure
{
    /// <summary>The response contained no JSON, or the JSON value was <c>null</c>.</summary>
    MissingOutput,

    /// <summary>The response was not valid JSON for the requested type, such as malformed, truncated or wrongly typed JSON.</summary>
    InvalidOutput
}

/// <summary>
/// Raised by <see cref="IAgentRunner.RunAsync{T}"/> when the model finished normally but its response could not be
/// converted to the requested type. Provider, tool, middleware, timeout and cancellation failures are never reported
/// with this type. The exception deliberately carries neither the model output nor the underlying parser exception,
/// because both can contain fragments of the response.
/// </summary>
public sealed class StructuredOutputException : Exception
{
    /// <summary>Creates the exception for the requested output type and failure category.</summary>
    public StructuredOutputException(Type outputType, StructuredOutputFailure failure)
        : base(CreateMessage(outputType, failure))
    {
        OutputType = outputType;
        Failure = failure;
    }

    /// <summary>The type the response was requested as.</summary>
    public Type OutputType { get; }

    /// <summary>The failure category.</summary>
    public StructuredOutputFailure Failure { get; }

    private static string CreateMessage(Type outputType, StructuredOutputFailure failure)
    {
        ArgumentNullException.ThrowIfNull(outputType);

        return failure == StructuredOutputFailure.MissingOutput
            ? $"The model response contained no structured output for {outputType.Name}."
            : $"The model response could not be converted to {outputType.Name}.";
    }
}
