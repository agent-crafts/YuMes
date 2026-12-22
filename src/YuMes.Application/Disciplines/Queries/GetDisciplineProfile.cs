using Mediator;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Disciplines.Queries;

public sealed record GetDisciplineProfileQuery(Guid DisciplineId) : IQuery<DisciplineProfile?>;

public sealed class GetDisciplineProfileHandler(IDisciplineRepository disciplines) : IQueryHandler<GetDisciplineProfileQuery, DisciplineProfile?>
{
    public async ValueTask<DisciplineProfile?> Handle(GetDisciplineProfileQuery query, CancellationToken token) =>
        query.DisciplineId == Guid.Empty ? null : await disciplines.GetProfileAsync(query.DisciplineId, token);
}
