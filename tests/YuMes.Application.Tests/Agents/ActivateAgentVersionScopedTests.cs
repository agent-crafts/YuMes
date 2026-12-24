using Mediator;
using YuMes.Application.Agents.Commands;
using YuMes.Application.Agents.Helpers;
using YuMes.Application.ProjectAgents.Commands;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public sealed class ActivateAgentVersionScopedTests
{
    [Theory]
    [InlineData(true, false, typeof(ActivateAgentVersionCommand))]
    [InlineData(true, true, typeof(ActivateProjectAgentVersionCommand))]
    [InlineData(false, true, typeof(ActivateProjectAgentVersionCommand))]
    public async Task Selects_catalog_or_project_activation(bool owner, bool projectMode, Type commandType)
    {
        var fixture = new Fixture(owner, manager: true);
        var result = await fixture.Handler.Handle(
            new(Guid.NewGuid(), Guid.NewGuid(), "Agent", projectMode, projectMode ? fixture.Context.ProjectId : null),
            default);

        Assert.IsType(commandType, Assert.Single(fixture.Commands));
        Assert.Equal(AgentSaveResult.Saved, result.Status);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, true, false)]
    public async Task Rejects_unauthorized_or_changed_scope_before_dispatch(
        bool manager, bool changedProject, bool inactive)
    {
        var fixture = new Fixture(owner: false, manager, inactive);
        var result = await fixture.Handler.Handle(
            new(Guid.NewGuid(), Guid.NewGuid(), "Agent", true,
                changedProject ? Guid.NewGuid() : fixture.Context.ProjectId),
            default);

        Assert.Empty(fixture.Commands);
        Assert.Equal(changedProject, result.ProjectChanged);
        Assert.Equal(changedProject ? AgentSaveResult.Conflict : AgentSaveResult.NotFound, result.Status);
    }

    [Fact]
    public async Task Rejects_project_activation_without_current_project()
    {
        var fixture = new Fixture(owner: false, manager: true, selected: false);
        var result = await fixture.Handler.Handle(new(
            Guid.NewGuid(), Guid.NewGuid(), "Agent", true, Guid.NewGuid()), default);

        Assert.Empty(fixture.Commands);
        Assert.Equal(AgentSaveResult.NotFound, result.Status);
    }

    private sealed class Fixture
    {
        public IApplicationContext Context { get; }
        public ActivateAgentVersionScopedHandler Handler { get; }
        public List<ICommand<AgentSaveResult>> Commands { get; } = [];

        public Fixture(bool owner, bool manager, bool inactive = false, bool selected = true)
        {
            var user = owner ? User.CreateOwner("owner", "owner@example.com")
                : User.CreateMember("member", "member@example.com");
            if (inactive)
            {
                user.Deactivate();
            }

            var project = Project.Create("Project");
            Context = new ActivationContext(user.Id, selected ? project.Id : null);
            var users = TestProxy<IUserRepository>.Create((_, _) => Task.FromResult<User?>(user));
            var projects = TestProxy<IProjectRepository>.Create((method, _) => method.Name switch
            {
                "IsManagerAsync" => Task.FromResult(manager),
                "GetByIdAsync" => Task.FromResult<Project?>(project),
                _ => throw new NotSupportedException(method.Name)
            });
            var sender = TestProxy<ISender>.Create((_, args) =>
            {
                var command = Assert.IsAssignableFrom<ICommand<AgentSaveResult>>(args![0]);
                Commands.Add(command);
                return ValueTask.FromResult(AgentSaveResult.Saved);
            });
            Handler = new(sender, new AgentVersionScopeAccess(Context, users,
                new ProjectManagementAccess(Context, projects, users)));
        }
    }

    private sealed record ActivationContext(Guid? UserId, Guid? ProjectId) : IApplicationContext;
}
