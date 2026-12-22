using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Departments.Commands;

public sealed record DeleteDepartmentCommand(Guid DepartmentId, string? ConfirmationName = null) : ICommand<DepartmentSaveResult>;

public sealed class DeleteDepartmentHandler(IDepartmentRepository departments, IUnitOfWork work) : ICommandHandler<DeleteDepartmentCommand, DepartmentSaveResult>
{
    public async ValueTask<DepartmentSaveResult> Handle(DeleteDepartmentCommand command, CancellationToken token) =>
        await work.ExecuteAsync(async ct =>
        {
            var entity = await departments.GetByIdAsync(command.DepartmentId, ct);
            if (entity is null || !entity.IsActive) return DepartmentSaveResult.NotFound;
            if (!string.Equals(entity.Name, command.ConfirmationName, StringComparison.Ordinal)) return DepartmentSaveResult.ConfirmationMismatch;
            return await departments.DeleteAsync(command.DepartmentId, ct);
        }, DepartmentSaveResult.Saved, _ => DepartmentSaveResult.Conflict, token);
}
