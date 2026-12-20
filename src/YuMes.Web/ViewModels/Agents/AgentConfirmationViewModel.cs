using YuMes.Application.Agents.Queries;
using YuMes.Domain.Enums;

namespace YuMes.Web.ViewModels.Agents;

public enum AgentConfirmationAction { Enable, Disable, Delete, Activate }

public sealed record AgentConfirmationViewModel(AgentDetails Agent, AgentConfirmationAction Action, bool NameMismatch, AgentVersionDetails? Version = null)
{
    public string ActionLabel => Version is { } target ? $"Activate version {target.VersionNumber}" : $"{Action} agent";
    public string Effect => Action switch
    {
        AgentConfirmationAction.Enable => "Allows versions to be activated again. Existing settings and version history are kept.",
        AgentConfirmationAction.Disable => "Prevents version activation until the agent is enabled again. Published settings and version history are kept.",
        AgentConfirmationAction.Delete => "Removes the agent from the roster. Its record and version history are retained, but it can no longer be edited in Agent Studio.",
        AgentConfirmationAction.Activate => Agent.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active) is { } current
            ? $"Version {Version!.VersionNumber} will become active and version {current.VersionNumber} will be archived."
            : $"Version {Version!.VersionNumber} will become this agent’s active version.",
        _ => throw new ArgumentOutOfRangeException(nameof(Action))
    };
}