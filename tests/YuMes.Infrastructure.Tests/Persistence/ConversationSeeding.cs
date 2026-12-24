using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Services;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Tests.Persistence;

internal sealed record ConversationSeed(Guid MemberId, Guid ProjectId, Guid AgentId, Guid ProjectAgentId);

internal sealed class TestApplicationContext(Guid userId, Guid projectId) : IApplicationContext
{
    public Guid? UserId { get; } = userId;
    public Guid? ProjectId { get; } = projectId;
}

internal static class ConversationSeeding
{
    /// <summary>Creates a project member, a project and an agent enabled there with an active version.</summary>
    internal static async Task<ConversationSeed> SeedAsync(PostgresFixture database)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var member = User.CreateMember($"subject-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.test");
        var discipline = Discipline.Create($"Discipline {Guid.NewGuid():N}");
        var project = Project.Create($"Project {Guid.NewGuid():N}");
        context.AddRange(member, discipline, project);
        await context.SaveChangesAsync();

        var agent = Agent.Create($"Agent {Guid.NewGuid():N}", null, discipline.Id);
        var source = agent.AddDraft("Base instructions", "model", 0.2m);
        agent.Activate(source);
        context.Agents.Add(agent);
        context.ProjectMembers.Add(ProjectMember.Create(project.Id, member.Id, UserRole.ProjectManager));
        await context.SaveChangesAsync();

        var projectAgent = ProjectAgent.Create(project.Id, agent.Id);
        projectAgent.InitializeVersion(source);
        projectAgent.Enable();
        context.ProjectAgents.Add(projectAgent);
        await context.SaveChangesAsync();
        return new ConversationSeed(member.Id, project.Id, agent.Id, projectAgent.Id);
    }

    internal static async Task<Guid> AddMemberAsync(PostgresFixture database, Guid projectId)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var user = User.CreateMember($"subject-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.test");
        context.Users.Add(user);
        await context.SaveChangesAsync();
        context.ProjectMembers.Add(ProjectMember.Create(projectId, user.Id, UserRole.ProjectManager));
        await context.SaveChangesAsync();
        return user.Id;
    }

    internal static async Task PublishNewerVersionAsync(PostgresFixture database, Guid projectAgentId, string model)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var projectAgent = await context.ProjectAgents
            .Include(p => p.Versions)
            .SingleAsync(p => p.Id == projectAgentId);
        projectAgent.Activate(projectAgent.AddDraft("Newer instructions", model, 0.3m));
        await context.SaveChangesAsync();
    }
}
