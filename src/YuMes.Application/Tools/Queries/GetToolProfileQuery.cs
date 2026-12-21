namespace YuMes.Application.Tools.Queries;

public sealed record ToolProfileResult(ToolSummary Tool, IReadOnlyList<AgentSummary> AvailableAgents, bool CanManageStatus = false, Guid? IntegrationId = null, string? IntegrationName = null);
