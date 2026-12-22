using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Departments.Commands;

public sealed record UpdateDepartmentCommand(Guid DepartmentId, string Name, string? Description = null) : ICommand<DepartmentSaveResult>;

public sealed class UpdateDepartmentHandler(IDepartmentRepository departments, IUnitOfWork work) : ICommandHandler<UpdateDepartmentCommand, DepartmentSaveResult>
{
    public async ValueTask<DepartmentSaveResult> Handle(UpdateDepartmentCommand command, CancellationToken token) =>
        await work.ExecuteAsync(ct => departments.UpdateAsync(command.DepartmentId, command.Name, command.Description, ct), DepartmentSaveResult.Saved, _ => DepartmentSaveResult.Conflict, token);
}
