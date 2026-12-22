using Mediator;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Departments.Queries;

public sealed class ListDepartmentsHandler(IDepartmentRepository departments)
{
    public Task<IReadOnlyList<DepartmentSummary>> HandleAsync(CancellationToken token = default) =>
        departments.ListAsync(token);
}

public sealed record ListAgentDepartmentsQuery : IQuery<IReadOnlyList<DepartmentSummary>>;

public sealed class ListAgentDepartmentsHandler(IDepartmentRepository departments) : IQueryHandler<ListAgentDepartmentsQuery, IReadOnlyList<DepartmentSummary>>
{
    public async ValueTask<IReadOnlyList<DepartmentSummary>> Handle(ListAgentDepartmentsQuery query, CancellationToken token) => await departments.ListAsync(token);
}
