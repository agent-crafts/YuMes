using Microsoft.Extensions.DependencyInjection;
using YuMes.Application;
using YuMes.Application.Agents.Enums;
using YuMes.Application.Agents.Helpers;
using YuMes.Application.Agents.Queries;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public sealed class GetAgentDraftScopeTests
{
    [Fact]
    public async Task Project_draft_get_resolves_explicit_project_without_selected_project()
    {
        var fixture = new Fixture();

        var result = await fixture.Handler.Handle(
            new GetAgentDraftQuery(fixture.Agent.Id, null, null, ProjectId: fixture.Project.Id),
            default);

        Assert.Equal(AgentSelectionStatus.Found, result.Status);
        Assert.Equal(fixture.Project.Id, result.Agent!.ProjectId);
        Assert.Equal(1, fixture.AgentIdentityReads);
    }

    [Fact]
    public async Task Stale_project_redisplay_is_rejected_before_loading_agent()
    {
        var fixture = new Fixture();

        var result = await fixture.Handler.Handle(
            new GetAgentDraftQuery(
                fixture.Agent.Id,
                null,
                null,
                Redisplay: true,
                ProjectId: Guid.NewGuid(),
                ProjectVersions: true),
            default);

        Assert.Equal(AgentSelectionStatus.NotFound, result.Status);
        Assert.Equal(0, fixture.AgentIdentityReads);
    }

    [Fact]
    public void Application_registration_resolves_agent_version_scope_access()
    {
        var services = new ServiceCollection();
        services.AddScoped<IApplicationContext>(_ => new TestApplicationContext());
        services.AddScoped<IUserRepository>(_ => null!);
        services.AddScoped<IProjectRepository>(_ => null!);
        services.AddApplication();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AgentVersionScopeAccess>());
    }

    private sealed class Fixture
    {
        public User User { get; } = User.CreateMember("manager", "manager@example.com");
        public Project Project { get; } = Project.Create("Project");
        public Agent Agent { get; } = Agent.Create("Agent", null, Guid.NewGuid());
        public GetAgentDraftHandler Handler { get; }
        public int AgentIdentityReads { get; private set; }

        public Fixture()
        {
            var context = new TestApplicationContext(User.Id);
            var users = TestProxy<IUserRepository>.Create((_, _) => Task.FromResult<User?>(User));
            var projects = TestProxy<IProjectRepository>.Create((method, args) => method.Name switch
            {
                "IsManagerAsync" => Task.FromResult(true),
                "GetByIdAsync" => Task.FromResult<Project?>(Equals(args![0], Project.Id) ? Project : null),
                _ => throw new NotSupportedException(method.Name)
            });
            var agents = TestProxy<IAgentRepository>.Create((method, _) =>
            {
                Assert.Equal("GetIdentityByIdAsync", method.Name);
                AgentIdentityReads++;
                return Task.FromResult<Agent?>(Agent);
            });
            var assignments = TestProxy<IProjectAgentRepository>.Create((_, _) =>
                Task.FromResult<ProjectAgent?>(null));
            var disciplines = TestProxy<IDisciplineRepository>.Create((_, _) =>
                Task.FromResult<Discipline?>(null));

            Handler = new GetAgentDraftHandler(
                null!,
                new DraftConfig(),
                new AgentVersionScopeAccess(context, users, new ProjectManagementAccess(context, projects, users)),
                agents,
                assignments,
                disciplines);
        }
    }

    private sealed class TestApplicationContext(Guid? userId = null, Guid? projectId = null) : IApplicationContext
    {
        public Guid? UserId => userId;
        public Guid? ProjectId => projectId;
    }

    private sealed class DraftConfig : IConfigService
    {
        public string? DefaultModel => "default-model";
    }
}
