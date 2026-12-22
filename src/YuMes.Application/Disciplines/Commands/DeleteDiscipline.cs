using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Disciplines.Commands;

public sealed record DeleteDisciplineCommand(Guid DisciplineId, string? ConfirmationName = null) : ICommand<DisciplineSaveResult>;

public sealed class DeleteDisciplineHandler(IDisciplineRepository disciplines, IUnitOfWork work) : ICommandHandler<DeleteDisciplineCommand, DisciplineSaveResult>
{
    public async ValueTask<DisciplineSaveResult> Handle(DeleteDisciplineCommand command, CancellationToken token) =>
        await work.ExecuteAsync(async ct =>
        {
            var entity = await disciplines.GetByIdAsync(command.DisciplineId, ct);
            if (entity is null || !entity.IsActive) return DisciplineSaveResult.NotFound;
            if (!string.Equals(entity.Name, command.ConfirmationName, StringComparison.Ordinal)) return DisciplineSaveResult.ConfirmationMismatch;
            return await disciplines.DeleteAsync(command.DisciplineId, ct);
        }, DisciplineSaveResult.Saved, _ => DisciplineSaveResult.Conflict, token);
}
