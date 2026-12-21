using Mediator;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentQuery(Guid AgentId) : IQuery<AgentDetails?>;

public sealed record AgentDetails(Guid Id, string Name, AgentRole Role, string? Description, AgentStatus Status,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? UpdatedAtUtc, IReadOnlyList<AgentVersionDetails> Versions)
{
    internal static AgentDetails From(Agent agent) => new(agent.Id, agent.Name, agent.Role, agent.Description, agent.Status,
        agent.CreatedAtUtc, agent.UpdatedAtUtc,
        agent.Versions.OrderByDescending(v => v.VersionNumber).Select(v => new AgentVersionDetails(v.Id, v.VersionNumber,
            v.Status, v.Instructions, v.Model, v.Temperature, v.HasConfiguredModel, agent.CanActivate(v), v.ActivatedAtUtc)).ToList().AsReadOnly());
}

public sealed record AgentVersionDetails(Guid Id, int VersionNumber, AgentVersionStatus Status, string Instructions,
    string Model, decimal Temperature, bool HasConfiguredModel, bool CanActivate, DateTimeOffset? ActivatedAtUtc);

public sealed class GetAgentHandler(IAgentRepository agents) : IQueryHandler<GetAgentQuery, AgentDetails?>
{
    public async ValueTask<AgentDetails?> Handle(GetAgentQuery query, CancellationToken token)
    {
        var agent = await agents.GetByIdAsync(query.AgentId, token);
        return agent is null ? null : AgentDetails.From(agent);
    }
}
