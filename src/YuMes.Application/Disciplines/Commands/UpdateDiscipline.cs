using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Disciplines.Commands;

public sealed record UpdateDisciplineCommand(Guid DisciplineId, string Name, string? Description = null) : ICommand<DisciplineSaveResult>;

public sealed class UpdateDisciplineHandler(IDisciplineRepository disciplines, IUnitOfWork work) : ICommandHandler<UpdateDisciplineCommand, DisciplineSaveResult>
{
    public async ValueTask<DisciplineSaveResult> Handle(UpdateDisciplineCommand command, CancellationToken token) =>
        await work.ExecuteAsync(ct => disciplines.UpdateAsync(command.DisciplineId, command.Name, command.Description, ct), DisciplineSaveResult.Saved, _ => DisciplineSaveResult.Conflict, token);
}
