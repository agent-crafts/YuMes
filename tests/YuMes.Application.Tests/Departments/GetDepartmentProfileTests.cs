using System.Linq.Expressions;
using YuMes.Application.Departments.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tests.Departments;

public sealed class GetDepartmentProfileTests
{
    [Fact]
    public async Task Returns_department_with_its_agents_and_propagates_cancellation()
    {
        var departmentId = Guid.NewGuid();
        var agent = new DepartmentAgentSummary(Guid.NewGuid(), "Engineer", AgentRole.SoftwareEngineer, 2, "configured-model");
        var profile = new DepartmentProfile(departmentId, "Engineering", "Engineering agents", [agent]);
        var repository = new Repository(profile);
        using var cancellation = new CancellationTokenSource();

        var result = await new GetDepartmentProfileHandler(repository).Handle(new GetDepartmentProfileQuery(departmentId), cancellation.Token);

        Assert.Same(profile, result);
        Assert.Equal(agent, Assert.Single(result!.Agents));
        Assert.Equal(departmentId, repository.RequestedId);
        Assert.Equal(cancellation.Token, repository.Token);
    }

    [Fact]
    public async Task Returns_empty_roster_for_department_without_agents()
    {
        var profile = new DepartmentProfile(Guid.NewGuid(), "Engineering", null, []);
        var result = await new GetDepartmentProfileHandler(new Repository(profile)).Handle(new GetDepartmentProfileQuery(profile.Id), default);

        Assert.NotNull(result);
        Assert.Empty(result.Agents);
    }

    [Fact]
    public async Task Unknown_department_returns_null_and_empty_id_does_not_query_repository()
    {
        var repository = new Repository(null);
        var handler = new GetDepartmentProfileHandler(repository);

        Assert.Null(await handler.Handle(new GetDepartmentProfileQuery(Guid.Empty), default));
        Assert.Null(repository.RequestedId);
        var missingId = Guid.NewGuid();
        Assert.Null(await handler.Handle(new GetDepartmentProfileQuery(missingId), default));
        Assert.Equal(missingId, repository.RequestedId);
    }

    private sealed class Repository(DepartmentProfile? profile) : IDepartmentRepository
    {
        public Guid? RequestedId { get; private set; }
        public CancellationToken Token { get; private set; }

        public Task<DepartmentProfile?> GetProfileAsync(Guid id, CancellationToken token)
        {
            RequestedId = id;
            Token = token;
            return Task.FromResult(profile?.Id == id ? profile : null);
        }

        public Task<IReadOnlyList<DepartmentSummary>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<DepartmentSaveResult> CreateAsync(Department department, CancellationToken token) => throw new NotSupportedException();
        public Task<DepartmentSaveResult> UpdateAsync(Guid id, string name, string? description, CancellationToken token) => throw new NotSupportedException();
        public Task<DepartmentSaveResult> DeleteAsync(Guid id, CancellationToken token) => throw new NotSupportedException();
        public Task<Department?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Department?> SingleOrDefaultAsync(Expression<Func<Department, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Department>> ListAsync(int skip = 0, int take = 50, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(Department entity) => throw new NotSupportedException();
        public void Update(Department entity) => throw new NotSupportedException();
        public void Remove(Department entity) => throw new NotSupportedException();
    }
}
