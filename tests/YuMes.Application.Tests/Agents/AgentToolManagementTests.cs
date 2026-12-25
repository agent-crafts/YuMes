using YuMes.Application.ProjectAgentTools.Commands;
using YuMes.Application.Projects.Helpers;
using YuMes.Application.Tools.Commands;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public sealed class AgentToolManagementTests
{
    [Theory]
    [InlineData(true, false, true, "Search", ToolManagementResult.Saved)]
    [InlineData(false, false, true, "Search", ToolManagementResult.ProjectChanged)]
    [InlineData(true, true, true, "Search", ToolManagementResult.ProjectChanged)]
    [InlineData(true, false, false, "Search", ToolManagementResult.AgentToolNotFound)]
    [InlineData(true, false, true, "search", ToolManagementResult.ConfirmationMismatch)]
    public async Task Agent_status_changes_require_current_project_access_and_assignment(
        bool manager, bool stale, bool assigned, string confirmation, ToolManagementResult expected)
    {
        var fixture = new Fixture(owner: false, manager);
        if (assigned)
        {
            fixture.Tool.GrantPermission(fixture.Agent.Id);
        }

        var result = await fixture.Status.Handle(
            new(stale ? fixture.OtherProjectAgent.ProjectId : fixture.Project.Id, fixture.Agent.Id, fixture.Tool.Id, ToolManagementAction.Enable,
                confirmation), default);

        Assert.Equal(expected, result);
        if (expected == ToolManagementResult.Saved)
        {
            var availability = Assert.Single(fixture.Availability);
            Assert.Equal(fixture.ProjectAgent.Id, availability.ProjectAgentId);
            Assert.Equal(ToolStatus.Active, availability.Status);
            Assert.Equal(fixture.Tool.Id, availability.ToolId);
            Assert.Equal(1, fixture.Work.Saves);
        }
        else
        {
            Assert.Empty(fixture.Availability);
            Assert.Equal(0, fixture.Work.Saves);
        }

        Assert.Equal(assigned, fixture.Tool.IsAllowed(fixture.Agent.Id));
    }

    [Theory]
    [InlineData(true, true, "Search", SetToolPermissionsResult.Saved)]
    [InlineData(false, true, "Search", SetToolPermissionsResult.NotFound)]
    [InlineData(true, false, "Search", SetToolPermissionsResult.NotFound)]
    [InlineData(true, true, "search", SetToolPermissionsResult.Invalid)]
    public async Task Removing_an_assignment_requires_an_owner_existing_agent_and_exact_confirmation(
        bool owner, bool existingAgent, string confirmation, SetToolPermissionsResult expected)
    {
        var fixture = new Fixture(owner, manager: true);
        fixture.Tool.GrantPermission(fixture.Agent.Id);

        var result = await fixture.Remove.Handle(
            new(fixture.Tool.Id, existingAgent ? fixture.Agent.Id : Guid.NewGuid(), confirmation), default);

        Assert.Equal(expected, result);
        Assert.Equal(expected != SetToolPermissionsResult.Saved, fixture.Tool.IsAllowed(fixture.Agent.Id));
        Assert.Equal(expected == SetToolPermissionsResult.Saved ? 1 : 0, fixture.Work.Saves);
        Assert.Empty(fixture.Availability);
    }

    [Fact]
    public async Task Enabling_and_disabling_one_project_agent_preserves_other_assignments()
    {
        var fixture = new Fixture(owner: true, manager: true);
        fixture.Tool.GrantPermission(fixture.Agent.Id);
        var other = ProjectAgentTool.Create(fixture.OtherProjectAgent.Id, fixture.Tool.Id);
        other.Enable();
        fixture.Availability.Add(other);

        Assert.Equal(ToolManagementResult.Saved, await fixture.Status.Handle(
            new(fixture.Project.Id, fixture.Agent.Id, fixture.Tool.Id, ToolManagementAction.Enable, "Search"), default));
        Assert.Equal(ToolManagementResult.Saved, await fixture.Status.Handle(
            new(fixture.Project.Id, fixture.Agent.Id, fixture.Tool.Id, ToolManagementAction.Disable, "Search"), default));

        Assert.Equal(2, fixture.Availability.Count);
        Assert.Equal(ToolStatus.Active, other.Status);
        Assert.Equal(ToolStatus.Disabled, fixture.Availability.Single(
            item => item.ProjectAgentId == fixture.ProjectAgent.Id).Status);
        Assert.True(fixture.Tool.IsAllowed(fixture.Agent.Id));
    }

    private sealed class Fixture
    {
        public Project Project { get; } = Project.Create("Project");
        public Agent Agent { get; } = Agent.Create("Agent", null, Guid.NewGuid());
        public ProjectAgent ProjectAgent { get; }
        public ProjectAgent OtherProjectAgent { get; }
        public Tool Tool { get; } = Tool.Create("search", "Search", "Search tool", ToolType.Native);
        public List<ProjectAgentTool> Availability { get; } = [];
        public TestWork Work { get; } = new();
        public SetProjectAgentToolStatusHandler Status { get; }
        public RemoveToolAgentHandler Remove { get; }

        public Fixture(bool owner, bool manager)
        {
            ProjectAgent = YuMes.Domain.Entities.ProjectAgent.Create(Project.Id, Agent.Id);
            OtherProjectAgent = YuMes.Domain.Entities.ProjectAgent.Create(Guid.NewGuid(), Agent.Id);
            var user = owner ? User.CreateOwner("owner", "owner@example.com")
                : User.CreateMember("member", "member@example.com");
            var context = new Context(user.Id, Project.Id);
            var users = TestProxy<IUserRepository>.Create((_, _) => Task.FromResult<User?>(user));
            var projects = TestProxy<IProjectRepository>.Create((method, args) => method.Name switch
            {
                nameof(IProjectRepository.IsManagerAsync) => Task.FromResult(manager),
                nameof(IProjectRepository.GetByIdAsync) => Task.FromResult<Project?>(Equals(args![0], Project.Id) ? Project : null),
                _ => throw new NotSupportedException(method.Name)
            });
            var tools = TestProxy<IToolRepository>.Create((_, _) => Task.FromResult<Tool?>(Tool));
            var agents = TestProxy<IAgentRepository>.Create((_, args) =>
                Task.FromResult<Agent?>(Equals(args![0], Agent.Id) ? Agent : null));
            var projectAgents = TestProxy<IProjectAgentRepository>.Create((method, args) =>
            {
                Assert.Equal(nameof(IProjectAgentRepository.GetTrackedAsync), method.Name);
                return Task.FromResult<ProjectAgent?>(Equals(args![1], Agent.Id) && Equals(args[0], Project.Id) ? ProjectAgent
                    : Equals(args[1], Agent.Id) && Equals(args[0], OtherProjectAgent.ProjectId) ? OtherProjectAgent : null);
            });
            var projectTools = TestProxy<IProjectAgentToolRepository>.Create((method, args) =>
            {
                if (method.Name == nameof(IProjectAgentToolRepository.Add))
                {
                    Availability.Add(Assert.IsType<ProjectAgentTool>(args![0]));
                    return null;
                }

                Assert.Equal(nameof(IProjectAgentToolRepository.GetTrackedAsync), method.Name);
                return Task.FromResult(Availability.SingleOrDefault(item =>
                    Equals(item.ProjectAgentId, args![0]) && Equals(item.ToolId, args[1])));
            });

            Status = new(projectAgents, tools, null!, null!, projectTools,
                new ProjectManagementAccess(context, projects, users), Work);
            Remove = new(tools, agents, context, users, Work);
        }
    }

    private sealed record Context(Guid? UserId, Guid? ProjectId) : IApplicationContext;

    private sealed class TestWork : IUnitOfWork
    {
        public int Saves { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken token = default)
        {
            Saves++;
            return Task.FromResult(1);
        }

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            Func<TResult, bool> succeeded,
            Func<PersistenceFailure, TResult> onFailure,
            CancellationToken token = default) => operation(token);
    }
}
