using Mediator;
using YuMes.Application.Agents.Enums;
using YuMes.Application.Agents.Queries;
using YuMes.Application.Agents.Helpers;
using YuMes.Application.Projects.Helpers;
using YuMes.Application.ProjectAgents.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public sealed class GetAgentProfileTests
{
    [Theory]
    [InlineData(true, true, false, "none", AgentSelectionStatus.Found)]
    [InlineData(true, true, false, "draft", AgentSelectionStatus.Found)]
    [InlineData(true, true, false, "active", AgentSelectionStatus.InvalidTransition)]
    [InlineData(true, true, false, "foreign", AgentSelectionStatus.NotFound)]
    [InlineData(true, true, false, "missing-agent", AgentSelectionStatus.NotFound)]
    [InlineData(false, true, false, "draft", AgentSelectionStatus.NotFound)]
    [InlineData(true, false, false, "draft", AgentSelectionStatus.NotFound)]
    [InlineData(true, true, true, "draft", AgentSelectionStatus.NotFound)]
    public async Task Playground_selection_requires_manageable_project_and_project_owned_draft(
        bool manager, bool selected, bool inactive, string selection, AgentSelectionStatus expected)
    {
        var fixture = new Fixture(owner: false, selected, manager, inactive);
        Guid? versionId = selection switch
        {
            "draft" => fixture.DraftId,
            "active" => fixture.ActiveId,
            "foreign" => fixture.Agent.AddDraft("Catalog draft", "catalog", 0.2m).Id,
            _ => null
        };
        var agentId = selection == "missing-agent" ? Guid.NewGuid() : fixture.Agent.Id;

        var result = await fixture.PlaygroundHandler.Handle(new(agentId, versionId), default);

        Assert.Equal(expected, result.Status);
        if (expected == AgentSelectionStatus.Found)
        {
            Assert.Equal(fixture.Context.ProjectId, result.Agent!.ProjectId);
        }
        else
        {
            Assert.Null(result.Agent);
        }
    }

    [Theory]
    [InlineData(true, true, false, false, false, false, "catalog")]
    [InlineData(true, true, true, false, false, false, "project")]
    [InlineData(false, true, true, true, false, false, "project")]
    [InlineData(false, true, false, false, false, false, null)]
    [InlineData(false, true, false, true, true, false, null)]
    [InlineData(true, false, true, false, false, false, "project")]
    [InlineData(false, false, false, true, false, false, null)]
    [InlineData(false, true, true, true, false, true, null)]
    public async Task Version_scope_requires_authorization_without_falling_back_from_project_mode(
        bool owner, bool selected, bool projectVersions, bool manager, bool inactive, bool missingAgent,
        string? expectedModel)
    {
        var fixture = new Fixture(owner, selected, manager, inactive);
        var id = missingAgent ? Guid.NewGuid() : fixture.Agent.Id;
        var result = await fixture.VersionHandler.Handle(new(id, projectVersions ? fixture.ProjectId : null), default);

        if (expectedModel is null)
        {
            Assert.Null(result);
        }
        else
        {
            Assert.NotNull(result);
            Assert.Equal(expectedModel, result.ActiveVersion?.Model);
            Assert.Equal(expectedModel == "project" ? fixture.ProjectId : null, result.ProjectId);
        }

        Assert.Equal(projectVersions && !inactive && (owner || manager) ? 1 : 0, fixture.ProjectReads);
        Assert.Equal(0, fixture.ToolReads);
    }

    [Theory]
    [InlineData(true, false, false, "catalog")]
    [InlineData(true, true, false, "catalog")]
    [InlineData(true, true, true, "project")]
    [InlineData(false, true, true, "project")]
    [InlineData(true, false, true, "project")]
    [InlineData(false, false, true, "project")]
    public async Task Profile_preserves_scope_summary_and_tool_visibility(
        bool owner, bool selected, bool projectVersions, string expectedModel)
    {
        var fixture = new Fixture(owner, selected, manager: !owner);
        var result = Assert.IsType<AgentProfile>(await fixture.Handler.Handle(
            new(fixture.Agent.Id, projectVersions ? fixture.ProjectId : null), default));

        Assert.Equal(expectedModel == "project" ? fixture.ProjectId : null, result.Agent.ProjectId);
        Assert.Equal(expectedModel, result.Agent.ActiveVersion?.Model);
        Assert.Equal(!owner || projectVersions, result.ProjectVersions);
        Assert.Equal(fixture.Tool, Assert.Single(result.Tools));
        Assert.Equal(owner && !projectVersions, result.AssignmentCatalog is not null);
        Assert.Equal(projectVersions ? 1 : 0, fixture.ProjectReads);
        Assert.Equal(result.Agent.ProjectId, fixture.ToolProjectId);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Unavailable_profiles_do_not_load_tools(bool inactive, bool missingAgent)
    {
        var fixture = new Fixture(owner: false, selected: true, manager: inactive || missingAgent, inactive);
        var id = missingAgent ? Guid.NewGuid() : fixture.Agent.Id;

        Assert.Null(await fixture.Handler.Handle(new(id, fixture.ProjectId), default));
        Assert.Equal(0, fixture.ToolReads);
    }

    private sealed class Context(Guid userId, Guid? projectId) : IApplicationContext
    {
        public Guid? UserId => userId;
        public Guid? ProjectId => projectId;
    }

    private sealed class Fixture
    {
        public Agent Agent { get; } = Agent.Create("Agent", null, Guid.NewGuid());
        public AgentToolSummary Tool { get; } = new(Guid.NewGuid(), "tool", "Tool", "Description", ToolType.Native);
        public Context Context { get; }
        public GetAgentProfileHandler Handler { get; }
        public GetAgentVersionScopeHandler VersionHandler { get; }
        public GetAgentPlaygroundHandler PlaygroundHandler { get; }
        public Guid ProjectId { get; }
        public Guid DraftId { get; }
        public Guid ActiveId { get; }
        public int ProjectReads { get; private set; }
        public int ToolReads { get; private set; }
        public Guid? ToolProjectId { get; private set; }

        public Fixture(bool owner, bool selected, bool manager, bool inactive = false)
        {
            var user = owner ? User.CreateOwner("owner", "owner@example.com")
                : User.CreateMember("member", "member@example.com");
            if (inactive)
            {
                user.Deactivate();
            }

            var project = Project.Create("Project");
            ProjectId = project.Id;
            Context = new Context(user.Id, selected ? project.Id : null);
            var published = Agent.AddDraft("Catalog instructions", "catalog", 0.2m);
            Agent.Activate(published);
            var assignment = ProjectAgent.Create(project.Id, Agent.Id);
            assignment.InitializeVersion(published);
            var active = assignment.AddDraft("Project instructions", "project", 0.2m);
            assignment.Activate(active);
            ActiveId = active.Id;
            DraftId = assignment.AddDraft("Draft instructions", "project", 0.2m).Id;
            assignment.Enable();
            var users = TestProxy<IUserRepository>.Create((_, _) => Task.FromResult<User?>(user));
            var projects = TestProxy<IProjectRepository>.Create((method, _) =>
            {
                if (method.Name == "IsManagerAsync")
                {
                    return Task.FromResult(manager);
                }

                Assert.Equal("GetByIdAsync", method.Name);
                ProjectReads++;
                return Task.FromResult<Project?>(project);
            });
            var agents = TestProxy<IAgentRepository>.Create((method, args) => method.Name switch
            {
                "GetIdentityByIdAsync" => Task.FromResult<Agent?>(Equals(args![0], Agent.Id) ? Agent : null),
                "GetActiveVersionSummaryAsync" => Task.FromResult<AgentVersionSummary?>(
                    new(1, published.Instructions, published.Model, published.Temperature, published.ActivatedAtUtc)),
                _ => throw new NotSupportedException(method.Name)
            });
            var assignments = TestProxy<IProjectAgentRepository>.Create((_, _) =>
                Task.FromResult<ProjectAgent?>(assignment));
            var disciplines = TestProxy<IDisciplineRepository>.Create((_, _) =>
                Task.FromResult<Discipline?>(null));
            var access = new ProjectManagementAccess(Context, projects, users);
            var projectVersions = new GetProjectAgentVersionsHandler(assignments, agents, access, Context, disciplines);
            var sender = TestProxy<ISender>.Create((method, args) =>
            {
                switch (args![0])
                {
                    case GetProjectAgentVersionsQuery query:
                        return projectVersions.Handle(query, (CancellationToken)args[1]!);
                    case GetAgentQuery { CatalogOnly: true }:
                        return ValueTask.FromResult<AgentDetails?>(new AgentDetails(
                            Agent.Id, Agent.Name, null, AgentStatus.Disabled, Agent.CreatedAtUtc, null, [],
                            ActiveVersion: new(1, published.Instructions, published.Model, published.Temperature,
                                published.ActivatedAtUtc)));
                    case GetAgentToolsQuery tools:
                        ToolProjectId = tools.ProjectId;
                        ToolReads++;
                        return ValueTask.FromResult<IReadOnlyList<AgentToolSummary>>([Tool]);
                    case GetAgentToolAssignmentCatalogQuery catalog when owner:
                        Assert.Null(catalog.ProjectId);
                        return ValueTask.FromResult(new AgentToolAssignmentCatalog([], []));
                    default:
                        throw new NotSupportedException(method.Name);
                }
            });
            Handler = new(Context, users, access, agents, assignments, disciplines, sender);
            VersionHandler = new(new AgentVersionScopeAccess(Context, users, access), agents, assignments, disciplines, sender);
            PlaygroundHandler = new(Context, sender);
        }
    }
}
