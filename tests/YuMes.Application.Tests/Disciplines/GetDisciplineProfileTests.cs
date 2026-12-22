using System.Linq.Expressions;
using YuMes.Application.Disciplines.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tests.Disciplines;

public sealed class GetDisciplineProfileTests
{
    [Fact]
    public async Task Returns_discipline_with_its_agents_and_propagates_cancellation()
    {
        var disciplineId = Guid.NewGuid();
        var agent = new DisciplineAgentSummary(Guid.NewGuid(), "Engineer", 2, "configured-model");
        var profile = new DisciplineProfile(disciplineId, "Engineering", "Engineering agents", [agent]);
        var repository = new Repository(profile);
        using var cancellation = new CancellationTokenSource();

        var result = await new GetDisciplineProfileHandler(repository).Handle(new GetDisciplineProfileQuery(disciplineId), cancellation.Token);

        Assert.Same(profile, result);
        Assert.Equal(agent, Assert.Single(result!.Agents));
        Assert.Equal(disciplineId, repository.RequestedId);
        Assert.Equal(cancellation.Token, repository.Token);
    }

    [Fact]
    public async Task Returns_empty_roster_for_discipline_without_agents()
    {
        var profile = new DisciplineProfile(Guid.NewGuid(), "Engineering", null, []);
        var result = await new GetDisciplineProfileHandler(new Repository(profile)).Handle(new GetDisciplineProfileQuery(profile.Id), default);

        Assert.NotNull(result);
        Assert.Empty(result.Agents);
    }

    [Fact]
    public async Task Unknown_discipline_returns_null_and_empty_id_does_not_query_repository()
    {
        var repository = new Repository(null);
        var handler = new GetDisciplineProfileHandler(repository);

        Assert.Null(await handler.Handle(new GetDisciplineProfileQuery(Guid.Empty), default));
        Assert.Null(repository.RequestedId);
        var missingId = Guid.NewGuid();
        Assert.Null(await handler.Handle(new GetDisciplineProfileQuery(missingId), default));
        Assert.Equal(missingId, repository.RequestedId);
    }

    private sealed class Repository(DisciplineProfile? profile) : IDisciplineRepository
    {
        public Guid? RequestedId { get; private set; }
        public CancellationToken Token { get; private set; }

        public Task<DisciplineProfile?> GetProfileAsync(Guid id, CancellationToken token)
        {
            RequestedId = id;
            Token = token;
            return Task.FromResult(profile?.Id == id ? profile : null);
        }

        public Task<IReadOnlyList<DisciplineSummary>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<DisciplineSaveResult> CreateAsync(Discipline discipline, CancellationToken token) => throw new NotSupportedException();
        public Task<DisciplineSaveResult> UpdateAsync(Guid id, string name, string? description, CancellationToken token) => throw new NotSupportedException();
        public Task<DisciplineSaveResult> DeleteAsync(Guid id, CancellationToken token) => throw new NotSupportedException();
        public Task<Discipline?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Discipline?> SingleOrDefaultAsync(Expression<Func<Discipline, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Discipline>> ListAsync(int skip = 0, int take = 50, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(Discipline entity) => throw new NotSupportedException();
        public void Update(Discipline entity) => throw new NotSupportedException();
        public void Remove(Discipline entity) => throw new NotSupportedException();
    }
}
