using Mediator;
using YuMes.Application.Agents.Commands;
using YuMes.Application.Agents.Helpers;
using YuMes.Application.ProjectAgents.Commands;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public sealed class SaveAgentDraftTests
{
    [Theory]
    [InlineData(true, false, false, typeof(AddAgentDraftCommand), AgentSaveResult.Saved)]
    [InlineData(true, false, true, typeof(UpdateAgentDraftCommand), AgentSaveResult.InvalidTransition)]
    [InlineData(true, true, false, typeof(AddProjectAgentDraftCommand), AgentSaveResult.Saved)]
    [InlineData(false, false, true, typeof(UpdateProjectAgentDraftCommand), AgentSaveResult.Conflict)]
    public async Task Dispatches_the_right_save_and_preserves_its_result(
        bool owner, bool projectMode, bool update, Type commandType, AgentSaveResult status)
    {
        var fixture = new Fixture(owner, manager: true);
        var projectId = projectMode || !owner ? fixture.Context.ProjectId : null;
        var command = new SaveAgentDraftCommand(
            Guid.NewGuid(), update ? Guid.NewGuid() : null, "Instructions", "model", 0.2m, projectId);

        var result = await fixture.Handler.Handle(command, default);

        Assert.IsType(commandType, Assert.Single(fixture.Dispatched));
        Assert.Equal(status, result.Status);
        Assert.False(result.ProjectChanged);
    }

    [Theory]
    [InlineData(false, false, true, false, false)]
    [InlineData(true, true, true, false, false)]
    [InlineData(true, false, false, false, false)]
    [InlineData(true, false, true, true, false)]
    public async Task Rejects_invalid_scope_before_dispatching_a_mutation(
        bool manager, bool inactive, bool selected, bool changed, bool expectedConflict)
    {
        var fixture = new Fixture(owner: false, manager, inactive, selected);
        var result = await fixture.Handler.Handle(new(
            Guid.NewGuid(), Guid.NewGuid(), "Instructions", "model", 0.2m,
            changed ? Guid.NewGuid() : fixture.Context.ProjectId), default);

        Assert.Empty(fixture.Dispatched);
        Assert.Equal(expectedConflict, result.ProjectChanged);
        Assert.Equal(expectedConflict ? AgentSaveResult.Conflict : AgentSaveResult.NotFound, result.Status);
    }

    private sealed class Fixture
    {
        public IApplicationContext Context { get; }
        public SaveAgentDraftHandler Handler { get; }
        public List<ICommand<AgentSaveResult>> Dispatched { get; } = [];

        public Fixture(bool owner, bool manager, bool inactive = false, bool selected = true)
        {
            var user = owner ? User.CreateOwner("owner", "owner@example.com")
                : User.CreateMember("member", "member@example.com");
            if (inactive)
            {
                user.Deactivate();
            }

            var project = Project.Create("Project");
            Context = new DraftContext(user.Id, selected ? project.Id : null);
            var users = TestProxy<IUserRepository>.Create((_, _) => Task.FromResult<User?>(user));
            var projects = TestProxy<IProjectRepository>.Create((method, args) => method.Name switch
            {
                "IsManagerAsync" => Task.FromResult(manager),
                "GetByIdAsync" => Task.FromResult<Project?>(Equals(args![0], project.Id) ? project : null),
                _ => throw new NotSupportedException(method.Name)
            });
            var sender = TestProxy<ISender>.Create((_, args) =>
            {
                var command = Assert.IsAssignableFrom<ICommand<AgentSaveResult>>(args![0]);
                Dispatched.Add(command);
                return ValueTask.FromResult(command switch
                {
                    UpdateAgentDraftCommand => AgentSaveResult.InvalidTransition,
                    UpdateProjectAgentDraftCommand => AgentSaveResult.Conflict,
                    _ => AgentSaveResult.Saved
                });
            });
            Handler = new SaveAgentDraftHandler(
                sender,
                new AgentVersionScopeAccess(Context, users, new ProjectManagementAccess(Context, projects, users)));
        }
    }

    private sealed record DraftContext(Guid? UserId, Guid? ProjectId) : IApplicationContext;
}
