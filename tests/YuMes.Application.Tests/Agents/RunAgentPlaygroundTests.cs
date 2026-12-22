using System.Linq.Expressions;
using YuMes.Agentic.Core;
using YuMes.Agentic.Tools;
using YuMes.Application.Agents.Commands;
using YuMes.Application.Agents.Enums;
using YuMes.Application.Tools;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public class RunAgentPlaygroundTests
{
    [Theory]
    [InlineData(AgentRole.ProductManager, true)]
    [InlineData(AgentRole.ProductManager, false)]
    [InlineData(AgentRole.Designer, true)]
    [InlineData(AgentRole.Designer, false)]
    [InlineData(AgentRole.SoftwareEngineer, true)]
    [InlineData(AgentRole.SoftwareEngineer, false)]
    [InlineData(AgentRole.QaEngineer, true)]
    [InlineData(AgentRole.QaEngineer, false)]
    [InlineData(AgentRole.DevOpsEngineer, true)]
    [InlineData(AgentRole.DevOpsEngineer, false)]
    [InlineData(AgentRole.SecurityAnalyst, true)]
    [InlineData(AgentRole.SecurityAnalyst, false)]
    public async Task Only_assigned_agents_receive_the_explicitly_allowed_tool(AgentRole role, bool allowed)
    {
        var agent = Agent.Create("Test agent", role, null, Guid.NewGuid());
        agent.Activate(agent.AddDraft("Test instructions", "test-model", 0.2m));
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(allowed ? agent.Id : Guid.NewGuid()),
                [new TestTool("list_engineering_agents"), new TestTool("create_agent_draft")]), new TestContext(), new ProjectAgents(agent.Id));

        var result = await handler.Handle(new RunAgentPlaygroundCommand(agent.Id, "Plan a feature", [], null), default);

        Assert.Equal(PlaygroundResultStatus.Completed, result.Status);
        var request = Assert.IsType<AgentRunRequest>(runtime.Request);
        if (allowed)
        {
            var tool = Assert.IsType<FunctionDefinition>(Assert.Single(request.Tools!));
            Assert.Equal("list_engineering_agents", tool.Name);
            Assert.NotNull(tool.Authorize);
        }
        else
            Assert.Empty(request.Tools!);
    }

    [Fact]
    public async Task Disabled_agent_cannot_run()
    {
        var agent = Agent.Create("Test agent", AgentRole.SoftwareEngineer, null, Guid.NewGuid());
        agent.Activate(agent.AddDraft("Test instructions", "test-model", 0.2m));

        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), [new TestTool("list_engineering_agents")]), new TestContext(), new ProjectAgents(agent.Id, enabled: false));

        var result = await handler.Handle(new RunAgentPlaygroundCommand(agent.Id, "Plan a feature", [], null), default);

        Assert.Equal(PlaygroundResultStatus.Unavailable, result.Status);
        Assert.Null(runtime.Request);
    }

    [Fact]
    public async Task Version_change_prevents_replaying_history()
    {
        var agent = Agent.Create("Test agent", AgentRole.SoftwareEngineer, null, Guid.NewGuid());
        var active = agent.AddDraft("Test instructions", "test-model", 0.2m);
        agent.Activate(active);
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), []), new TestContext(), new ProjectAgents(agent.Id));

        var result = await handler.Handle(new RunAgentPlaygroundCommand(agent.Id, "Continue",
            [new AgentConversationTurn("Previous question", "Previous answer")], Guid.NewGuid()), default);

        Assert.Equal(PlaygroundResultStatus.VersionChanged, result.Status);
        Assert.Null(runtime.Request);
    }

    private static IToolRepository Catalog(Guid agentId)
    {
        var tool = Tool.Create("list_engineering_agents", "List agents", "Description", ToolType.Native);
        tool.GrantPermission(agentId);
        tool.SetUserPermissions([UserRole.Owner]);
        return new ListToolsTests.Repository(tool, enabled: true);
    }

    private sealed class TestContext : IApplicationContext
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public Guid? ProjectId { get; } = Guid.NewGuid();
    }

    private sealed class ProjectAgents(Guid agentId, bool enabled = true) : IProjectAgentRepository
    {
        public Task<bool> IsEnabledForUserAsync(Guid projectId, Guid id, Guid userId, CancellationToken token) =>
            Task.FromResult(enabled && id == agentId && projectId != Guid.Empty && userId != Guid.Empty);
        public Task<IReadOnlyDictionary<Guid, AgentStatus>> ListStatusesAsync(Guid projectId, CancellationToken token) => throw new NotSupportedException();
        public Task<ProjectAgent?> GetTrackedAsync(Guid projectId, Guid id, CancellationToken token) => throw new NotSupportedException();
        public Task<AgentStatus> GetStatusAsync(Guid projectId, Guid id, CancellationToken token) => throw new NotSupportedException();
        public void Add(ProjectAgent assignment) => throw new NotSupportedException();
    }

    private sealed class TestTool(string name) : IFunctionProvider
    {
        public FunctionDefinition GetDefinition() => new FunctionDefinition(name, "Test tool", (Func<string>)(() => "test"));
    }

    private sealed class CapturingRuntime : IAgentRunner
    {
        public AgentRunRequest? Request { get; private set; }

        public Task<AgentRunResponse<T>> RunAsync<T>(AgentRunRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("Structured output is not used by this test double.");

        public Task<AgentRunResponse> RunAsync(AgentRunRequest request, CancellationToken cancellationToken = default)
        {
            Request = request;
            return Task.FromResult(new AgentRunResponse("Test output"));
        }
    }

    private sealed class TestRepository(Agent agent) : IAgentRepository
    {
        public Task<Agent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Agent?>(agent.Id == id && agent.IsActive ? agent : null);

        public Task<bool> ExistAllAsync(IReadOnlyCollection<Guid> ids, CancellationToken token = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<AgentSummary>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<bool> ArchiveActiveVersionAsync(AgentVersion? previous, CancellationToken token) => throw new NotSupportedException();
        public Task<Agent?> SingleOrDefaultAsync(Expression<Func<Agent, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Agent>> ListAsync(int skip = 0, int take = 50, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(Agent entity) => throw new NotSupportedException();
        public void Update(Agent entity) => throw new NotSupportedException();
        public void Remove(Agent entity) => throw new NotSupportedException();
    }
}
