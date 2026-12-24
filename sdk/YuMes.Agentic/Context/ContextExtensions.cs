using YuMes.Agentic.Context;

namespace YuMes.Agentic;

/// <summary>Provides configuration extensions for context validation limits.</summary>
public static class ContextExtensions
{
    /// <summary>Configures context limits. Repeated calls replace the previous configuration.</summary>
    public static AgentOptions UseContext(
        this AgentOptions options,
        Action<ContextOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        var context = new ContextOptions();
        configure?.Invoke(context);
        context.Validate();

        options.Context = context;

        return options;
    }
}
