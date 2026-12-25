using Mediator;
using YuMes.Agentic.Tools;
using YuMes.Application.Agents.Queries;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tools.Native.AgentManagement;

internal sealed class ListEngineeringAgentsTool(ISender sender) : IFunctionProvider
{
    public const string ToolName = "list_engineering_agents";

    public FunctionDefinition GetDefinition() => new FunctionDefinition(
        Name: ToolName,
        Description: "Lists only enabled YuMes agents in the selected project with their IDs, names, disciplines, descriptions and status. Does not indicate duty or workload availability.",
        Handler: (Func<CancellationToken, Task<IReadOnlyList<EngineeringTeamMember>>>)ListEngineeringAgentsAsync);

    private async Task<IReadOnlyList<EngineeringTeamMember>> ListEngineeringAgentsAsync(CancellationToken token)
    {
        var agents = await sender.Send(new ListAgentsQuery(), token);

        return agents.Where(agent => agent.Status == AgentStatus.Active)
            .Select(agent => new EngineeringTeamMember(
                agent.Id,
                agent.Name,
                agent.DisciplineName,
                agent.Description,
                agent.Status.ToString())).ToArray();
    }
}

internal sealed record EngineeringTeamMember(Guid Id, string Name, string DisciplineName, string? Description, string Status);
