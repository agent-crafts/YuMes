using System.Linq.Expressions;
using Microsoft.Extensions.Logging.Abstractions;
using YuMes.Agentic.Core;
using YuMes.Agentic.Context;
using YuMes.Agentic.Tools;
using YuMes.Application.Agents.Commands;
using YuMes.Application.Agents.Enums;
using YuMes.Application.Projects.Helpers;
using YuMes.Application.Tools;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public class RunAgentPlaygroundTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Only_assigned_agents_receive_the_explicitly_allowed_tool(bool allowed)
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        agent.Activate(agent.AddDraft("Test instructions", "test-model", 0.2m));
        var context = new TestContext();
        var assignments = new ProjectAgents(agent, context.ProjectId!.Value);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create(
            (method, args) => method.Name == "IsManagerAsync"
                ? Task.FromResult(false)
                : Task.FromResult<Project?>(context.Project));
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(allowed ? agent.Id : Guid.NewGuid()),
                [new TestTool("list_engineering_agents"), new TestTool("create_agent_draft")],
                NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects, new ProjectManagementAccess(context, projects, users));

        var draft = assignments.Assignment.AddDraft("Draft instructions", "draft-model", 0.4m);
        var result = await handler.Handle(
            new RunAgentPlaygroundCommand(agent.Id, "Plan a feature", [], null, draft.Id, context.ProjectId), default);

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
    public async Task Owner_can_test_an_explicit_draft_without_activating_it()
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        var active = agent.AddDraft("Active instructions", "active-model", 0.2m);
        agent.Activate(active);

        var context = new TestContext();
        var assignments = new ProjectAgents(agent, context.ProjectId!.Value);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create(
            (method, args) => method.Name == "IsManagerAsync"
                ? Task.FromResult(false)
                : Task.FromResult<Project?>(context.Project));
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), [], NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects,
            new ProjectManagementAccess(context, projects, users));

        var draft = assignments.Assignment.AddDraft("Draft instructions", "draft-model", 0.4m);
        var result = await handler.Handle(
            new RunAgentPlaygroundCommand(agent.Id, "Test draft", [], null, draft.Id, context.ProjectId),
            default);

        Assert.Equal(PlaygroundResultStatus.Completed, result.Status);
        Assert.Equal(draft.Id, result.ActiveVersionId);
        Assert.Equal(AgentVersionStatus.Draft, draft.Status);
        Assert.Equal(AgentVersionStatus.Active, active.Status);
    }

    [Theory]
    [InlineData("unauthorized")]
    [InlineData("inactive")]
    [InlineData("missing")]
    [InlineData("changed")]
    public async Task Invalid_project_scope_is_rejected_before_agent_lookup(string failure)
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        agent.Activate(agent.AddDraft("Active instructions", "active-model", 0.2m));
        var context = new TestContext();
        var assignments = new ProjectAgents(agent, context.ProjectId!.Value);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create(
            (method, args) => method.Name == "IsManagerAsync"
                ? Task.FromResult(false)
                : Task.FromResult<Project?>(context.Project));
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(null!, runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), [], NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects,
            new ProjectManagementAccess(context, projects, users));

        var draft = assignments.Assignment.AddDraft("Draft instructions", "draft-model", 0.2m);
        if (failure == "unauthorized")
        {
            context.User = User.CreateMember("member", "member@example.com");
        }
        else if (failure == "inactive")
        {
            context.User = User.CreateMember("inactive", "inactive@example.com");
            context.User.Deactivate();
        }

        var expectedProjectId = failure switch
        {
            "missing" => null,
            "changed" => Guid.NewGuid(),
            _ => context.ProjectId
        };
        var result = await handler.Handle(
            new RunAgentPlaygroundCommand(agent.Id, "Test draft", [], null, draft.Id, expectedProjectId),
            default);

        Assert.Equal(PlaygroundResultStatus.ProjectChanged, result.Status);
        Assert.Null(runtime.Request);
    }

    [Fact]
    public async Task Disabled_agent_cannot_run()
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        agent.Activate(agent.AddDraft("Test instructions", "test-model", 0.2m));

        var context = new TestContext();
        var assignments = new ProjectAgents(agent, context.ProjectId!.Value, enabled: false);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create(
            (method, args) => method.Name == "IsManagerAsync"
                ? Task.FromResult(false)
                : Task.FromResult<Project?>(context.Project));
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(
                Catalog(agent.Id),
                [new TestTool("list_engineering_agents")],
                NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects, new ProjectManagementAccess(context, projects, users));

        var draft = assignments.Assignment.AddDraft("Draft instructions", "draft-model", 0.4m);
        var result = await handler.Handle(
            new RunAgentPlaygroundCommand(agent.Id, "Plan a feature", [], null, draft.Id, context.ProjectId), default);

        Assert.Equal(PlaygroundResultStatus.Unavailable, result.Status);
        Assert.Null(runtime.Request);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Published_agents_cannot_run_through_the_legacy_endpoint(bool withHistory, bool withVersionHint)
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        var active = agent.AddDraft("Test instructions", "test-model", 0.2m);
        agent.Activate(active);
        var context = new TestContext();
        var assignments = new ProjectAgents(agent, context.ProjectId!.Value);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create(
            (method, args) => method.Name == "IsManagerAsync"
                ? Task.FromResult(false)
                : Task.FromResult<Project?>(context.Project));
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), [], NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects,
            new ProjectManagementAccess(context, projects, users));
        IReadOnlyList<AgentConversationTurn> history = withHistory
            ? [new AgentConversationTurn("Previous question", "Previous answer")]
            : [];
        var published = assignments.Assignment.Versions.Single(v => v.Status == AgentVersionStatus.Active);

        // No selected draft: rejected even with an empty history, the first message included.
        var noDraft = await handler.Handle(new RunAgentPlaygroundCommand(
            agent.Id, "First message", history, withVersionHint ? published.Id : null,
            ExpectedProjectId: context.ProjectId), default);
        // The active published version cannot be smuggled in as the "selected" version.
        var selectedPublished = await handler.Handle(new RunAgentPlaygroundCommand(
            agent.Id, "First message", history, null, published.Id, context.ProjectId), default);

        Assert.Equal(PlaygroundResultStatus.DraftRequired, noDraft.Status);
        Assert.Equal(PlaygroundResultStatus.Unavailable, selectedPublished.Status);
        Assert.Null(runtime.Request);
    }

    [Fact]
    public async Task Selected_drafts_are_denied_to_callers_who_cannot_manage_the_project()
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        agent.Activate(agent.AddDraft("Test instructions", "test-model", 0.2m));
        var context = new TestContext();
        context.User = User.CreateMember("member", "member@example.com");
        var assignments = new ProjectAgents(agent, context.ProjectId!.Value);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create((method, args) => method.Name switch
        {
            "IsAssignedAsync" => Task.FromResult(true),
            "IsManagerAsync" => Task.FromResult(false),
            _ => Task.FromResult<Project?>(context.Project)
        });
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), [], NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects,
            new ProjectManagementAccess(context, projects, users));
        var draft = assignments.Assignment.AddDraft("Draft instructions", "draft-model", 0.4m);

        var result = await handler.Handle(
            new RunAgentPlaygroundCommand(agent.Id, "Test", [], null, draft.Id, context.ProjectId), default);

        Assert.Equal(PlaygroundResultStatus.ProjectChanged, result.Status);
        Assert.Null(runtime.Request);
    }

    [Fact]
    public async Task Draft_history_is_still_client_driven_and_bound_to_the_draft_version()
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        var active = agent.AddDraft("Active instructions", "active-model", 0.2m);
        agent.Activate(active);
        var context = new TestContext();
        var assignments = new ProjectAgents(agent, context.ProjectId!.Value);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create(
            (method, args) => method.Name == "IsManagerAsync"
                ? Task.FromResult(false)
                : Task.FromResult<Project?>(context.Project));
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), [], NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects,
            new ProjectManagementAccess(context, projects, users));
        var draft = assignments.Assignment.AddDraft("Draft instructions", "draft-model", 0.4m);
        var turns = new[] { new AgentConversationTurn("Previous question", "Previous answer") };

        var stale = await handler.Handle(new RunAgentPlaygroundCommand(
            agent.Id, "Continue", turns, Guid.NewGuid(), draft.Id, context.ProjectId), default);
        var accepted = await handler.Handle(new RunAgentPlaygroundCommand(
            agent.Id, "Continue", turns, draft.Id, draft.Id, context.ProjectId), default);

        Assert.Equal(PlaygroundResultStatus.VersionChanged, stale.Status);
        Assert.Equal(PlaygroundResultStatus.Completed, accepted.Status);
        Assert.Single(runtime.Request!.History!);
    }

    [Theory]
    [InlineData(UserRole.Owner, true, true, true)]
    [InlineData(UserRole.ProjectManager, true, true, true)]
    [InlineData(UserRole.ProjectManager, true, false, true)]
    [InlineData(UserRole.Owner, true, true, false)]
    [InlineData(UserRole.ProjectManager, false, true, false)]
    public async Task Execution_context_contains_only_authorized_profile_data(
        UserRole role,
        bool assigned,
        bool hasDescription,
        bool hasDisplayName)
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        agent.Activate(agent.AddDraft("Test instructions", "test-model", 0.2m));
        var context = new TestContext();
        var displayName = hasDisplayName ? "Test person" : null;
        context.User = role == UserRole.Owner
            ? User.CreateOwner("subject", "person@example.com", displayName)
            : User.CreateMember("subject", "person@example.com", displayName);
        context.Project.Update("Test project", hasDescription ? "Project description" : null, null);

        var assignments = new ProjectAgents(agent, context.ProjectId!.Value);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create((method, args) => method.Name switch
        {
            "IsAssignedAsync" => Task.FromResult(assigned),
            "IsManagerAsync" => Task.FromResult(role == UserRole.ProjectManager),
            _ => Task.FromResult<Project?>(context.Project)
        });
        var runtime = new CapturingRuntime();
        var handler = new RunAgentPlaygroundHandler(
            new TestRepository(agent),
            runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), [], NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects, new ProjectManagementAccess(context, projects, users));

        var draft = assignments.Assignment.AddDraft("Draft instructions", "draft-model", 0.4m);
        var result = await handler.Handle(
            new RunAgentPlaygroundCommand(agent.Id, "Test", [], null, draft.Id, context.ProjectId), default);

        if (!assigned)
        {
            Assert.Equal(PlaygroundResultStatus.Unavailable, result.Status);
            Assert.Null(runtime.Request);
            return;
        }

        Assert.Equal(PlaygroundResultStatus.Completed, result.Status);
        var request = Assert.IsType<AgentRunRequest>(runtime.Request);
        var executionContext = Assert.IsType<AgentContext>(request.Context);
        var expected = new List<ContextItem>();

        if (hasDisplayName)
        {
            expected.Add(new("user.displayName", "Test person"));
        }

        expected.Add(new("user.projectRole", role.ToString()));
        expected.Add(new("project.name", "Test project"));

        if (hasDescription)
        {
            expected.Add(new("project.description", "Project description"));
        }

        Assert.Equal(expected.ToArray(), executionContext.Items.ToArray());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Revoked_access_during_execution_withholds_output(bool revokeManagement)
    {
        var agent = Agent.Create("Test agent", null, Guid.NewGuid());
        agent.Activate(agent.AddDraft("Test instructions", "test-model", 0.2m));
        var context = new TestContext { User = User.CreateMember("member", "member@example.com") };
        var canManage = true;
        var assignments = new ProjectAgents(agent, context.ProjectId!.Value);
        var users = TestProxy<IUserRepository>.Create((method, args) => Task.FromResult<User?>(context.User));
        var projects = TestProxy<IProjectRepository>.Create((method, args) =>
            method.Name switch
            {
                "IsManagerAsync" => Task.FromResult(canManage),
                "IsAssignedAsync" => Task.FromResult(true),
                _ => Task.FromResult<Project?>(context.Project)
            });
        var runtime = new CapturingRuntime
        {
            OnRun = () =>
            {
                if (revokeManagement)
                {
                    canManage = false;
                }
                else
                {
                    assignments.Assignment.Disable();
                }
            }
        };
        var handler = new RunAgentPlaygroundHandler(new TestRepository(agent), runtime,
            new AuthorizedToolProvider(Catalog(agent.Id), [], NullLogger<AuthorizedToolProvider>.Instance),
            context, assignments, users, projects, new ProjectManagementAccess(context, projects, users));
        var draft = assignments.Assignment.AddDraft("Draft instructions", "draft-model", 0.4m);

        var result = await handler.Handle(
            new RunAgentPlaygroundCommand(agent.Id, "Test", [], null, draft.Id, context.ProjectId), default);

        Assert.NotNull(runtime.Request);
        Assert.Equal(revokeManagement ? PlaygroundResultStatus.ProjectChanged : PlaygroundResultStatus.Unavailable,
            result.Status);
        Assert.Null(result.Output);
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
        public User User { get; set; } = User.CreateOwner("owner", "owner@example.com");
        public Project Project { get; } = Project.Create("Test project");
        public Guid? UserId => User.Id;
        public Guid? ProjectId => Project.Id;
    }

    private sealed class ProjectAgents : IProjectAgentRepository
    {
        public ProjectAgent Assignment { get; }
        public ProjectAgents(Agent agent, Guid projectId, bool enabled = true)
        {
            Assignment = ProjectAgent.Create(projectId, agent.Id);
            Assignment.InitializeVersion(agent.Versions.Single(v => v.Status == AgentVersionStatus.Active));

            if (enabled)
            {
                Assignment.Enable();
            }
        }
        public Task<bool> IsEnabledForUserAsync(
            Guid projectId,
            Guid id,
            Guid userId,
            CancellationToken token) =>
            Task.FromResult(Assignment.Status == AgentStatus.Active && id == Assignment.AgentId && projectId == Assignment.ProjectId && userId != Guid.Empty);
        public Task<IReadOnlyDictionary<Guid, AgentStatus>> ListStatusesAsync(
            Guid projectId,
            CancellationToken token) => throw new NotSupportedException();
        public Task<ProjectAgent?> GetTrackedAsync(
            Guid projectId,
            Guid id,
            CancellationToken token) => Task.FromResult<ProjectAgent?>(projectId == Assignment.ProjectId && id == Assignment.AgentId ? Assignment : null);
        public Task<AgentStatus> GetStatusAsync(
            Guid projectId,
            Guid id,
            CancellationToken token) => throw new NotSupportedException();
        public void Add(ProjectAgent assignment) => throw new NotSupportedException();
    }

    private sealed class TestTool(string name) : IFunctionProvider
    {
        public FunctionDefinition GetDefinition() => new FunctionDefinition(name, "Test tool", (Func<string>)(() => "test"));
    }

    private sealed class CapturingRuntime : IAgentRunner
    {
        public AgentRunRequest? Request { get; private set; }
        public Action? OnRun { get; init; }

        public Task<AgentRunResponse<T>> RunAsync<T>(
            AgentRunRequest request,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException("Structured output is not used by this test double.");

        public Task<AgentRunResponse> RunAsync(
            AgentRunRequest request,
            CancellationToken cancellationToken = default)
        {
            Request = request;
            OnRun?.Invoke();
            return Task.FromResult(new AgentRunResponse("Test output"));
        }
    }

    private sealed class TestRepository(Agent agent) : IAgentRepository
    {
        public Task<Agent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Agent?>(agent.Id == id && agent.IsActive ? agent : null);

        public Task<bool> ExistAllAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken token = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<AgentSummary>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<bool> ArchiveActiveVersionAsync(
            AgentVersion? previous,
            CancellationToken token) => throw new NotSupportedException();
        public Task<Agent?> SingleOrDefaultAsync(
            Expression<Func<Agent, bool>> predicate,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Agent>> ListAsync(
            int skip = 0,
            int take = 50,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(Agent entity) => throw new NotSupportedException();
        public void Update(Agent entity) => throw new NotSupportedException();
        public void Remove(Agent entity) => throw new NotSupportedException();
    }
}
