using Mediator;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Departments.Queries;

public sealed record ListDepartmentsQuery : IQuery<IReadOnlyList<DepartmentSummary>>;

public sealed class ListDepartmentsHandler(IDepartmentRepository departments) : IQueryHandler<ListDepartmentsQuery, IReadOnlyList<DepartmentSummary>>
{
    public async ValueTask<IReadOnlyList<DepartmentSummary>> Handle(ListDepartmentsQuery query, CancellationToken token) =>
        await departments.ListAsync(token);
}
