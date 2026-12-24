using YuMes.Agentic.Core;

namespace YuMes.Agentic.Tests.Runtime;

public sealed class AgentRunnerTests
{
    [Fact]
    public void Contracts_DoNotReferenceAiFrameworkOrImplementation()
    {
        Assert.DoesNotContain(typeof(IAgentRunner).Assembly.GetReferencedAssemblies(), r =>
            r.Name == "YuMes.Agentic" || r.Name!.StartsWith("Microsoft.Agents.", StringComparison.Ordinal) ||
            r.Name.StartsWith("Microsoft.Extensions.AI", StringComparison.Ordinal));
    }

    [Fact]
    public void Implementation_ExposesOnlyCompositionContracts()
    {
        var exported = typeof(DependencyInjection).Assembly.GetExportedTypes();

        Assert.Equal(8, exported.Length);
        Assert.Contains(typeof(ContextExtensions), exported);
        Assert.Contains(typeof(YuMes.Agentic.Context.ContextOptions), exported);
        Assert.Contains(typeof(OpenAIExtensions), exported);
        Assert.Contains(typeof(MiddlewareExtensions), exported);
        Assert.Contains(typeof(ToolInvocationBudgetExtensions), exported);
        Assert.Contains(typeof(YuMes.Agentic.Middleware.ToolInvocationBudget.ToolInvocationBudgetOptions), exported);
        Assert.Contains(typeof(DependencyInjection), exported);
        Assert.Contains(typeof(AgentOptions), exported);
    }
}
