using YuMes.Application.ProjectTools.Commands;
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
            new(stale ? Guid.NewGuid() : fixture.Project.Id, fixture.Tool.Id, ToolManagementAction.Enable,
                confirmation, AgentId: fixture.Agent.Id), default);

        Assert.Equal(expected, result);
        if (expected == ToolManagementResult.Saved)
        {
            var availability = Assert.Single(fixture.Availability);
            Assert.Equal(fixture.Project.Id, availability.ProjectId);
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

    private sealed class Fixture
    {
        public Project Project { get; } = Project.Create("Project");
        public Agent Agent { get; } = Agent.Create("Agent", null, Guid.NewGuid());
        public Tool Tool { get; } = Tool.Create("search", "Search", "Search tool", ToolType.Native);
        public List<ProjectTool> Availability { get; } = [];
        public TestWork Work { get; } = new();
        public SetProjectToolStatusHandler Status { get; }
        public RemoveToolAgentHandler Remove { get; }

        public Fixture(bool owner, bool manager)
        {
            var user = owner ? User.CreateOwner("owner", "owner@example.com")
                : User.CreateMember("member", "member@example.com");
            var context = new Context(user.Id, Project.Id);
            var users = TestProxy<IUserRepository>.Create((_, _) => Task.FromResult<User?>(user));
            var projects = TestProxy<IProjectRepository>.Create((method, _) => method.Name switch
            {
                nameof(IProjectRepository.IsManagerAsync) => Task.FromResult(manager),
                nameof(IProjectRepository.GetByIdAsync) => Task.FromResult<Project?>(Project),
                _ => throw new NotSupportedException(method.Name)
            });
            var tools = TestProxy<IToolRepository>.Create((_, _) => Task.FromResult<Tool?>(Tool));
            var agents = TestProxy<IAgentRepository>.Create((_, args) =>
                Task.FromResult<Agent?>(Equals(args![0], Agent.Id) ? Agent : null));
            var projectTools = TestProxy<IProjectToolRepository>.Create((method, args) =>
            {
                if (method.Name == nameof(IProjectToolRepository.Add))
                {
                    Availability.Add(Assert.IsType<ProjectTool>(args![0]));
                    return null;
                }

                Assert.Equal(nameof(IProjectToolRepository.GetTrackedAsync), method.Name);
                return Task.FromResult<ProjectTool?>(null);
            });

            Status = new(context, users, projects, tools, null!, null!, projectTools,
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
