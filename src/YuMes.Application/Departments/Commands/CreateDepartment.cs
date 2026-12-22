using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Departments.Commands;

public sealed record CreateDepartmentCommand(string Name, string? Description = null) : ICommand<DepartmentSaveResult>;

public sealed class CreateDepartmentHandler(IDepartmentRepository departments, IUnitOfWork work) : ICommandHandler<CreateDepartmentCommand, DepartmentSaveResult>
{
    public async ValueTask<DepartmentSaveResult> Handle(CreateDepartmentCommand command, CancellationToken token) =>
        await work.ExecuteAsync(ct => departments.CreateAsync(Department.Create(command.Name, command.Description), ct), DepartmentSaveResult.Saved, _ => DepartmentSaveResult.Conflict, token);
}
