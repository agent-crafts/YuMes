using Mediator;
using YuMes.Agentic.Tools;
using YuMes.Application.Agents.Queries;

namespace YuMes.Application.Tools.Native.AgentManagement;

internal sealed class ListEngineeringAgentsTool(ISender sender) : IFunctionProvider
{
    public const string ToolName = "list_engineering_agents";

    public FunctionDefinition GetDefinition() => new FunctionDefinition(
        Name: ToolName,
        Description: "Lists configured YuMes agents with their IDs, names, departments, descriptions and availability in the selected project. Does not indicate duty or workload availability.",
        Handler: (Func<CancellationToken, Task<IReadOnlyList<EngineeringTeamMember>>>)ListEngineeringAgentsAsync);

    private async Task<IReadOnlyList<EngineeringTeamMember>> ListEngineeringAgentsAsync(CancellationToken token)
    {
        var agents = await sender.Send(new ListAgentsQuery(), token);

        return agents.Select(agent => new EngineeringTeamMember(
            agent.Id,
            agent.Name,
            agent.DepartmentName,
            agent.Description,
            agent.Status.ToString())).ToArray();
    }
}

internal sealed record EngineeringTeamMember(Guid Id, string Name, string DepartmentName, string? Description, string Status);
