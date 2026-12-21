using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Application.Agents.Commands;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure;
using YuMes.Infrastructure.Persistence;

namespace YuMes.IntegrationTests.Repositories;

public class AgentRepositoryTests
{
    [PostgreSqlFact]
    public async Task Agents_are_persisted_and_soft_deleted_records_are_filtered()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:YuMes"] = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES")
        }).Build();
        await using var provider = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var repository = scope.ServiceProvider.GetRequiredService<IAgentRepository>();
        async Task<AgentSaveResult> AddAsync(Agent entity, CancellationToken token)
        {
            repository.Add(entity);
            try { await db.SaveChangesAsync(token); return AgentSaveResult.Saved; }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
            { db.ChangeTracker.Clear(); return AgentSaveResult.DuplicateName; }
        }
        async Task<AgentSaveResult> SaveAsync() { await db.SaveChangesAsync(); return AgentSaveResult.Saved; }
        await using var transaction = await db.Database.BeginTransactionAsync();
        var agent = Agent.Create($"Mira {Guid.NewGuid():N}", AgentRole.ProductManager, "Draft a plan.");
        agent.AddDraft("Draft a plan.", "test-model", 0.20m);

        Assert.Equal(AgentSaveResult.Saved, await AddAsync(agent, default));
        var duplicate = Agent.Create(agent.Name.ToUpperInvariant(), AgentRole.ProductManager, null);
        Assert.Equal(AgentSaveResult.DuplicateName, await AddAsync(duplicate, default));
        db.ChangeTracker.Clear();
        Assert.True(await repository.ExistAllAsync([]));
        Assert.True(await repository.ExistAllAsync([agent.Id, agent.Id]));
        Assert.False(await repository.ExistAllAsync([agent.Id, Guid.NewGuid()]));
        var draftSummary = Assert.Single(await repository.ListAsync(default), a => a.Id == agent.Id);
        Assert.Null(draftSummary.ActiveVersionNumber);
        Assert.Null(draftSummary.ActiveModel);
        var loaded = Assert.IsType<Agent>(await repository.GetByIdAsync(agent.Id, default));
        loaded.Update(loaded.Name, AgentRole.ProductManager, "Review the plan.", AgentStatus.Disabled);
        Assert.Equal(AgentSaveResult.Saved, await SaveAsync());
        db.ChangeTracker.Clear();
        loaded = Assert.IsType<Agent>(await repository.GetByIdAsync(agent.Id, default));
        Assert.Equal(AgentStatus.Disabled, loaded.Status);
        Assert.True(await repository.ExistAllAsync([agent.Id]));
        Assert.Equal(AgentRole.ProductManager, loaded.Role);
        Assert.Equal("Review the plan.", loaded.Description);
        Assert.Equal("Review the plan.", Assert.Single(await repository.ListAsync(default), a => a.Id == agent.Id).Description);
        Assert.Equal("Draft a plan.", Assert.Single(loaded.Versions).Instructions);
        Assert.Equal(8, Assert.Single(await db.Database.SqlQuery<int>($"SELECT role FROM agents WHERE id = {agent.Id}").ToListAsync()));
        Assert.Equal(1, Assert.Single(await db.Database.SqlQuery<int>($"SELECT status FROM agents WHERE id = {agent.Id}").ToListAsync()));
        Assert.Equal(0, Assert.Single(await db.Database.SqlQuery<int>($"SELECT status FROM agent_versions WHERE agent_id = {agent.Id}").ToListAsync()));

        loaded.SoftDelete();
        Assert.Equal(AgentSaveResult.Saved, await SaveAsync());
        db.ChangeTracker.Clear();
        Assert.Null(await repository.GetByIdAsync(agent.Id, default));
        Assert.False(await repository.ExistAllAsync([agent.Id]));
        Assert.DoesNotContain(await repository.ListAsync(default), a => a.Id == agent.Id);
        var retained = await db.Agents.IgnoreQueryFilters().SingleAsync(a => a.Id == agent.Id);
        Assert.NotNull(retained.DeletedAtUtc);
        Assert.Null(await db.AgentVersions.SingleOrDefaultAsync(v => v.AgentId == agent.Id));
        Assert.NotNull(await db.AgentVersions.IgnoreQueryFilters().SingleOrDefaultAsync(v => v.AgentId == agent.Id));
        Assert.Equal(AgentSaveResult.Saved, await AddAsync(Agent.Create(agent.Name, AgentRole.ProductManager, null), default));
        await transaction.RollbackAsync();
    }

    [PostgreSqlFact]
    public async Task Activating_a_second_version_archives_the_first_atomically()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:YuMes"] = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES")
        }).Build();
        await using var provider = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var repository = scope.ServiceProvider.GetRequiredService<IAgentRepository>();
        async Task<AgentSaveResult> AddAsync(Agent entity, CancellationToken token)
        {
            repository.Add(entity);
            try { await db.SaveChangesAsync(token); return AgentSaveResult.Saved; }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
            { db.ChangeTracker.Clear(); return AgentSaveResult.DuplicateName; }
        }
        var activate = new ActivateAgentVersionHandler(repository, scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
        var addDraft = new AddAgentDraftHandler(repository, scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
        var agent = Agent.Create($"Activation {Guid.NewGuid():N}", AgentRole.ProductManager, null);
        var first = agent.AddDraft("First", "test-model", 0.20m);
        try
        {
            Assert.Equal(AgentSaveResult.Saved, await AddAsync(agent, default));
            db.ChangeTracker.Clear();
            Assert.Equal(AgentSaveResult.Saved, await activate.Handle(new(agent.Id, first.Id, agent.Name), default));
            db.ChangeTracker.Clear();
            Assert.Equal(AgentSaveResult.Saved, await addDraft.Handle(new(agent.Id, "Second", "replacement-model", 0.25m), default));
            db.ChangeTracker.Clear();
            var second = await db.AgentVersions.SingleAsync(v => v.AgentId == agent.Id && v.VersionNumber == 2);
            Assert.Equal(AgentSaveResult.Saved, await activate.Handle(new(agent.Id, second.Id, agent.Name), default));
            db.ChangeTracker.Clear();
            var versions = await db.AgentVersions.Where(v => v.AgentId == agent.Id).OrderBy(v => v.VersionNumber).ToListAsync();
            Assert.Collection(versions, v => Assert.Equal(AgentVersionStatus.Archived, v.Status), v => Assert.Equal(AgentVersionStatus.Active, v.Status));
            Assert.Equal(new[] { 2, 1 }, await db.Database.SqlQuery<int>($"SELECT status FROM agent_versions WHERE agent_id = {agent.Id} ORDER BY version_number").ToListAsync());
            var summary = Assert.Single(await repository.ListAsync(default), a => a.Id == agent.Id);
            Assert.Equal(2, summary.ActiveVersionNumber);
            Assert.Equal("replacement-model", summary.ActiveModel);
            Assert.Null(summary.Description);

            var firstPublishedAt = versions[0].ActivatedAtUtc;
            db.ChangeTracker.Clear();
            Assert.Equal(AgentSaveResult.Saved, await activate.Handle(new(agent.Id, first.Id, agent.Name), default));
            db.ChangeTracker.Clear();
            var restored = await db.AgentVersions.Where(v => v.AgentId == agent.Id).OrderBy(v => v.VersionNumber).ToListAsync();
            Assert.Collection(restored, v => Assert.Equal(AgentVersionStatus.Active, v.Status), v => Assert.Equal(AgentVersionStatus.Archived, v.Status));
            Assert.Equal(firstPublishedAt, restored[0].ActivatedAtUtc);
            Assert.Equal(1, Assert.Single(await repository.ListAsync(default), a => a.Id == agent.Id).ActiveVersionNumber);
        }
        finally
        {
            await db.AgentVersions.IgnoreQueryFilters().Where(v => v.AgentId == agent.Id).ExecuteDeleteAsync();
            await db.Agents.IgnoreQueryFilters().Where(a => a.Id == agent.Id).ExecuteDeleteAsync();
        }
    }
}