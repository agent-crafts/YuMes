using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public sealed record AuthorizedTool(Guid Id, string Name, string Description, ToolType Type, string? Endpoint = null, string? RemoteName = null, Guid? ServerId = null, McpAuthenticationType AuthenticationType = McpAuthenticationType.None, Guid? ProjectId = null);

public interface IToolRepository : IGenericRepository<Tool>
{
    Task<IReadOnlyList<AuthorizedTool>> ListAuthorizedAsync(Guid agentId, Guid userId, CancellationToken token = default);
    Task<bool> IsAuthorizedAsync(AuthorizedTool tool, Guid agentId, Guid userId, CancellationToken token = default);
    Task<IReadOnlyList<AuthorizedTool>> ListAuthorizedForProjectAsync(Guid projectId, Guid agentId, Guid userId, CancellationToken token = default) => throw new NotSupportedException();
    Task<bool> IsAuthorizedForProjectAsync(Guid projectId, AuthorizedTool tool, Guid agentId, Guid userId, CancellationToken token = default) => throw new NotSupportedException();
    Task<IReadOnlyList<string>> ListAllowedNamesAsync(Guid agentId, Guid userId, ToolType type, CancellationToken token = default);
    Task<IReadOnlyList<Tool>> ListAsync(CancellationToken token);
    Task<IReadOnlyList<Tool>> ListTrackedByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken token = default);
    Task<IReadOnlyList<Tool>> ListFilteredAsync(ToolType type, Guid? serverId, CancellationToken token);
    Task<Tool?> GetNativeByNameIncludingDeletedAsync(string name, CancellationToken token = default);
}
