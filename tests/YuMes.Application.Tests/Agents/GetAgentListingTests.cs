using YuMes.Application.Agents.Queries;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public class GetAgentListingTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Owner_receives_catalog_listing_when_requested(bool hasSelectedProject)
    {
        var owner = User.CreateOwner("owner", "owner@example.com");
        var project = Project.Create("Project");
        var context = new ListingContext(owner.Id, hasSelectedProject ? project.Id : null);
        var catalogAgents = new AgentSummary[] { Summary() };
        var handler = CreateHandler(
            context,
            owner,
            project,
            false,
            catalogAgents,
            []);

        var result = await handler.Handle(new GetAgentListingQuery(CatalogOnly: hasSelectedProject), CancellationToken.None);

        Assert.Null(result.Project);
        Assert.Equal(catalogAgents, result.CatalogAgents);
        Assert.Null(result.ProjectAgents);
    }

    [Fact]
    public async Task Owner_with_project_receives_project_listing()
    {
        var owner = User.CreateOwner("owner", "owner@example.com");
        var project = Project.Create("Project");
        var context = new ListingContext(owner.Id, project.Id);
        var projectAgents = new ProjectAgentSummary[]
        {
            new(Guid.NewGuid(), "Agent", "Engineering", AgentStatus.Active, 1, 2)
        };
        var handler = CreateHandler(context, owner, project, false, [], projectAgents);

        var result = await handler.Handle(new GetAgentListingQuery(), CancellationToken.None);

        Assert.Equal(project, result.Project);
        Assert.NotNull(result.CatalogAgents);
        Assert.Equal(projectAgents, result.ProjectAgents);
    }

    [Fact]
    public async Task Authorized_project_manager_receives_project_listing_and_tool_counts()
    {
        var manager = User.CreateMember("manager", "manager@example.com");
        var project = Project.Create("Project");
        var context = new ListingContext(manager.Id, project.Id);
        var projectAgents = new ProjectAgentSummary[]
        {
            new(Guid.NewGuid(), "Agent", "Engineering", AgentStatus.Active, 1, 3)
        };
        var handler = CreateHandler(context, manager, project, true, [], projectAgents);

        var result = await handler.Handle(new GetAgentListingQuery(), CancellationToken.None);

        Assert.Equal(project, result.Project);
        Assert.NotNull(result.CatalogAgents);
        Assert.Equal(projectAgents, result.ProjectAgents);
        Assert.Equal(3, result.ProjectAgentToolCounts![projectAgents[0].Id]);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Unauthorized_or_inactive_user_receives_no_listing(bool isActive, bool isManager)
    {
        var user = User.CreateMember("member", "member@example.com");

        if (!isActive)
        {
            user.Deactivate();
        }

        var project = Project.Create("Project");
        var context = new ListingContext(user.Id, project.Id);
        var handler = CreateHandler(context, user, project, isManager, [], []);

        var result = await handler.Handle(new GetAgentListingQuery(), CancellationToken.None);

        Assert.Null(result.Project);
        Assert.Null(result.CatalogAgents);
        Assert.Null(result.ProjectAgents);
    }

    [Fact]
    public async Task Missing_user_does_not_receive_catalog_listing()
    {
        var context = new ListingContext(null, null);
        var handler = CreateHandler(context, null, Project.Create("Project"), false, [], []);

        var result = await handler.Handle(new GetAgentListingQuery(), CancellationToken.None);

        Assert.Null(result.CatalogAgents);
        Assert.Null(result.ProjectAgents);
    }

    private static GetAgentListingHandler CreateHandler(
        ListingContext context,
        User? user,
        Project project,
        bool isManager,
        IReadOnlyList<AgentSummary> catalogAgents,
        IReadOnlyList<ProjectAgentSummary> projectAgents)
    {
        var users = TestProxy<IUserRepository>.Create((method, _) =>
            method.Name == "GetByIdAsync"
                ? Task.FromResult(user)
                : throw new NotSupportedException(method.Name));
        var projects = TestProxy<IProjectRepository>.Create((method, args) => method.Name switch
        {
            "IsManagerAsync" => Task.FromResult(isManager),
            "GetByIdAsync" => Task.FromResult<Project?>((Guid)args![0]! == project.Id ? project : null),
            _ => throw new NotSupportedException(method.Name)
        });
        var agents = TestProxy<IAgentRepository>.Create((method, _) => method.Name switch
        {
            "ListAsync" => Task.FromResult(catalogAgents),
            "ListForProjectAsync" => Task.FromResult(projectAgents),
            _ => throw new NotSupportedException(method.Name)
        });

        return new GetAgentListingHandler(
            context,
            users,
            new ProjectManagementAccess(context, projects, users),
            agents);
    }

    private static AgentSummary Summary() =>
        new(Guid.NewGuid(), "Catalog agent", "Engineering", AgentStatus.Active, 1, "model");

    private sealed class ListingContext(Guid? userId, Guid? projectId) : IApplicationContext
    {
        public Guid? UserId { get; } = userId;
        public Guid? ProjectId { get; } = projectId;
    }
}
