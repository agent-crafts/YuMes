using Mediator;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentQuery(Guid AgentId) : IQuery<AgentDetails?>;

public sealed record AgentDetails(Guid Id, string Name, AgentRole Role, string? Description, AgentStatus Status,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? UpdatedAtUtc, IReadOnlyList<AgentVersionDetails> Versions, Guid? ProjectId = null, string? ProjectName = null, Guid DepartmentId = default, string? DepartmentName = null)
{
    internal static AgentDetails From(Agent agent, AgentStatus status, Project? project, string? departmentName) => new(agent.Id, agent.Name, agent.Role, agent.Description, status,
        agent.CreatedAtUtc, agent.UpdatedAtUtc,
        agent.Versions.OrderByDescending(v => v.VersionNumber).Select(v => new AgentVersionDetails(v.Id, v.VersionNumber,
            v.Status, v.Instructions, v.Model, v.Temperature, v.HasConfiguredModel, agent.CanActivate(v), v.ActivatedAtUtc)).ToList().AsReadOnly(), project?.Id, project?.Name, agent.DepartmentId, departmentName);
}

public sealed record AgentVersionDetails(Guid Id, int VersionNumber, AgentVersionStatus Status, string Instructions,
    string Model, decimal Temperature, bool HasConfiguredModel, bool CanActivate, DateTimeOffset? ActivatedAtUtc);

public sealed class GetAgentHandler(IAgentRepository agents, IProjectAgentRepository projectAgents, IProjectRepository projects, IApplicationContext context, IDepartmentRepository departments) : IQueryHandler<GetAgentQuery, AgentDetails?>
{
    public async ValueTask<AgentDetails?> Handle(GetAgentQuery query, CancellationToken token)
    {
        var agent = await agents.GetByIdAsync(query.AgentId, token);
        if (agent is null) return null;
        var project = context.ProjectId is Guid projectId ? await projects.GetByIdAsync(projectId, token) : null;
        var status = project is null ? AgentStatus.Disabled : await projectAgents.GetStatusAsync(project.Id, agent.Id, token);
        var department = await departments.GetByIdAsync(agent.DepartmentId, token);
        return AgentDetails.From(agent, status, project, department?.Name);
    }
}
