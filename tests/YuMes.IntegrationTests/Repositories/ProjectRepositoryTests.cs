using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure;
using YuMes.Infrastructure.Persistence;

namespace YuMes.IntegrationTests.Repositories;

public sealed class ProjectRepositoryTests
{
    [PostgreSqlFact]
    public async Task Project_manager_is_scoped_to_one_project_and_transfer_updates_membership()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:YuMes"] = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES")
        }).Build();
        await using var provider = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var projects = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var first = Project.Create($"First {Guid.NewGuid():N}");
        var second = Project.Create($"Second {Guid.NewGuid():N}");
        var manager = User.CreateMember(Guid.NewGuid().ToString(), $"{Guid.NewGuid():N}@example.com");
        var replacement = User.CreateMember(Guid.NewGuid().ToString(), $"{Guid.NewGuid():N}@example.com");
        db.AddRange(first, second, manager, replacement);
        await db.SaveChangesAsync();

        Assert.Equal(ProjectSaveResult.InvalidRole, await projects.AssignMemberAsync(first.Id, manager.Id, UserRole.Owner, default));
        Assert.Equal(ProjectSaveResult.Saved, await projects.AssignMemberAsync(first.Id, manager.Id, UserRole.ProjectManager, default));
        await db.SaveChangesAsync();
        Assert.True(await projects.IsManagerAsync(first.Id, manager.Id, default));
        Assert.False(await projects.IsManagerAsync(second.Id, manager.Id, default));
        Assert.Equal(ProjectSaveResult.ManagerRequired, await projects.RemoveMemberAsync(first.Id, manager.Id, default));
        Assert.Equal(ProjectSaveResult.Saved, await projects.AssignMemberAsync(first.Id, replacement.Id, UserRole.User, default));
        await db.SaveChangesAsync();
        Assert.False(await projects.IsManagerAsync(first.Id, replacement.Id, default));
        Assert.Equal(ProjectSaveResult.Saved, await projects.SetMemberRoleAsync(first.Id, replacement.Id, UserRole.ProjectManager, default));
        await db.SaveChangesAsync();
        Assert.False(await projects.IsManagerAsync(first.Id, manager.Id, default));
        Assert.True(await projects.IsManagerAsync(first.Id, replacement.Id, default));
        var members = await projects.ListMembersAsync(first.Id, default);
        Assert.Equal(UserRole.User, Assert.Single(members, m => m.UserId == manager.Id).Role);
        Assert.Equal(UserRole.ProjectManager, Assert.Single(members, m => m.UserId == replacement.Id).Role);
        await transaction.RollbackAsync();
    }
}
