using Mediator;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Departments.Queries;

public sealed record GetDepartmentProfileQuery(Guid DepartmentId) : IQuery<DepartmentProfile?>;

public sealed class GetDepartmentProfileHandler(IDepartmentRepository departments) : IQueryHandler<GetDepartmentProfileQuery, DepartmentProfile?>
{
    public async ValueTask<DepartmentProfile?> Handle(GetDepartmentProfileQuery query, CancellationToken token) =>
        query.DepartmentId == Guid.Empty ? null : await departments.GetProfileAsync(query.DepartmentId, token);
}
