using Mediator;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Disciplines.Queries;

public sealed record ListDisciplinesQuery : IQuery<IReadOnlyList<DisciplineSummary>>;

public sealed class ListDisciplinesHandler(IDisciplineRepository disciplines) : IQueryHandler<ListDisciplinesQuery, IReadOnlyList<DisciplineSummary>>
{
    public async ValueTask<IReadOnlyList<DisciplineSummary>> Handle(ListDisciplinesQuery query, CancellationToken token) =>
        await disciplines.ListAsync(token);
}
