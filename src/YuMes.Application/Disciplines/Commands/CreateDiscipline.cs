using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Disciplines.Commands;

public sealed record CreateDisciplineCommand(string Name, string? Description = null) : ICommand<DisciplineSaveResult>;

public sealed class CreateDisciplineHandler(IDisciplineRepository disciplines, IUnitOfWork work) : ICommandHandler<CreateDisciplineCommand, DisciplineSaveResult>
{
    public async ValueTask<DisciplineSaveResult> Handle(CreateDisciplineCommand command, CancellationToken token) =>
        await work.ExecuteAsync(ct => disciplines.CreateAsync(Discipline.Create(command.Name, command.Description), ct), DisciplineSaveResult.Saved, _ => DisciplineSaveResult.Conflict, token);
}
