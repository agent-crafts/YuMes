using Mediator;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Tools;
using YuMes.Application.Agents.Queries;
using YuMes.Application.Tests.Agents;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tests.Tools;

public sealed class ListEngineeringAgentsToolTests
{
    [Fact]
    public async Task Returns_only_agents_enabled_in_current_project()
    {
        var enabled = new AgentSummary(Guid.NewGuid(), "Enabled", "Engineering", AgentStatus.Active, 1, "model");
        var disabled = new AgentSummary(Guid.NewGuid(), "Disabled", "Engineering", AgentStatus.Disabled, 1, "model");
        IReadOnlyList<AgentSummary> agents = [enabled, disabled];
        var sender = TestProxy<ISender>.Create((method, args) =>
        {
            Assert.IsType<ListAgentsQuery>(args![0]);
            return new ValueTask<IReadOnlyList<AgentSummary>>(agents);
        });

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton(sender);
        services.AddSingleton(TestProxy<IAgentRepository>.Create((method, _) =>
            throw new NotSupportedException(method.Name)));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var tool = Assert.Single(scope.ServiceProvider.GetServices<IFunctionProvider>()).GetDefinition();

        var task = Assert.IsAssignableFrom<Task>(tool.Handler.DynamicInvoke(CancellationToken.None));
        await task;
        var result = Assert.IsAssignableFrom<System.Collections.IEnumerable>(
            task.GetType().GetProperty("Result")!.GetValue(task));
        var member = Assert.Single(result.Cast<object>());

        Assert.Equal(enabled.Id, member.GetType().GetProperty("Id")!.GetValue(member));
    }
}
