using System.Linq.Expressions;
using YuMes.Application.Tools.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tests.Agents;

public class ListToolsTests
{
    [Fact]
    public async Task Lists_persisted_tools_with_status_and_permissions()
    {
        var tool = Tool.Create("list_engineering_agents", "Persisted display name", "Persisted description", ToolType.Native);
        var agentId = Guid.NewGuid();
        tool.GrantPermission(agentId);
        var repository = new Repository(tool);
        var servers = new ServerRepository([]);
        var catalog = await new ListToolsHandler(repository, servers, new ProjectTools(), null!).Handle(new ListToolsQuery(), default);
        var result = Assert.Single(catalog.Tools);
        Assert.Empty(catalog.Servers);
        Assert.Null(catalog.SelectedServer);
        Assert.Equal(0, servers.ListCalls);
        Assert.Equal(tool.Id, result.Id);
        Assert.Equal(tool.DisplayName, result.DisplayName);
        Assert.Equal(tool.Description, result.Description);
        Assert.Equal(ToolStatus.Disabled, result.Status);
        Assert.Equal(agentId, Assert.Single(result.AssignedAgentIds));
    }

    [Fact]
    public async Task Profile_uses_repository_lookup()
    {
        var tool = Tool.Create("list_engineering_agents", "List agents", "Description", ToolType.Native, """{"type":"object"}""");
        var agents = new AgentRepository();
        var handler = new GetToolProfileHandler(
            TestProxy<Mediator.ISender>.Create((method, args) => new ValueTask<Project?>((Project?)null)),
            new Repository(tool),
            agents,
            new ProjectTools(),
            null!,
            null!,
            null!,
            null!);
        var profile = await handler.Handle(new GetToolProfileQuery(tool.Id, null, true), default);
        Assert.NotNull(profile);
        Assert.Equal(tool.Id, profile.Profile.Tool.Id);
        Assert.Equal(tool.InputSchema, profile.Profile.Tool.InputSchema);
        Assert.Equal(agents.Summary, Assert.Single(profile.Profile.AvailableAgents));
        Assert.Null(await handler.Handle(new GetToolProfileQuery(Guid.NewGuid(), null, true), default));
        Assert.Equal(1, agents.ListCalls);
    }

    [Fact]
    public async Task Mcp_catalog_sorts_integrations_and_resolves_selected_or_fallback_server()
    {
        var z = McpServer.Create("Zulu", "https://example.org/z");
        var a = McpServer.Create("alpha", "https://example.org/a");
        var tool = Tool.Create("remote_tool", "Remote tool", "Description", ToolType.Mcp, """{"type":"object"}""");
        var tools = new Repository(tool);
        var handler = new ListToolsHandler(tools, new ServerRepository([z, a]), new ProjectTools(), null!);

        var explicitSelection = await handler.Handle(new ListToolsQuery(ToolType.Mcp, z.Id), default);
        Assert.Equal(new[] { a.Id, z.Id }, explicitSelection.Servers.Select(server => server.Id));
        Assert.Equal(z.Id, explicitSelection.SelectedServer!.Id);
        Assert.Equal(z.Id, tools.LastServerId);
        Assert.Equal(tool.Id, Assert.Single(explicitSelection.Tools).Id);

        var fallback = await handler.Handle(new ListToolsQuery(ToolType.Mcp, Guid.NewGuid()), default);
        Assert.Equal(a.Id, fallback.SelectedServer!.Id);
        Assert.Equal(a.Id, tools.LastServerId);

        var defaultSelection = await handler.Handle(new ListToolsQuery(ToolType.Mcp), default);
        Assert.Equal(a.Id, defaultSelection.SelectedServer!.Id);

        var empty = await new ListToolsHandler(tools, new ServerRepository([]), new ProjectTools(), null!)
            .Handle(new ListToolsQuery(ToolType.Mcp), default);
        Assert.Empty(empty.Servers);
        Assert.Null(empty.SelectedServer);
        Assert.Null(tools.LastServerId);
        Assert.Empty(empty.Tools);
    }

    [Fact]
    public async Task Tool_agent_search_checks_tool_existence_before_searching()
    {
        var tool = Tool.Create("list_engineering_agents", "List agents", "Description", ToolType.Native);
        var agents = new AgentRepository();
        var handler = new SearchToolAgentsHandler(new Repository(tool), agents);

        Assert.Null(await handler.Handle(new SearchToolAgentsQuery(Guid.NewGuid(), "engineer"), default));
        Assert.Equal(0, agents.SearchCalls);

        var matches = await handler.Handle(new SearchToolAgentsQuery(tool.Id, "engineer"), default);
        Assert.NotNull(matches);
        Assert.Equal(agents.Summary, Assert.Single(matches));
        Assert.Equal("engineer", agents.LastQuery);
        Assert.Equal(1, agents.SearchCalls);
    }

    [Fact]
    public async Task Catalog_status_is_project_specific_and_missing_assignments_are_disabled()
    {
        var tool = Tool.Create("test", "Test", "Description", ToolType.Native);
        var project = Guid.NewGuid();
        var statuses = new ProjectTools(project, tool.Id);
        var handler = new ListToolsHandler(new Repository(tool), new ServerRepository([]), statuses, null!);
        Assert.Equal(ToolStatus.Active, Assert.Single((await handler.Handle(new ListToolsQuery(ProjectId: project), default)).Tools).Status);
        Assert.Equal(ToolStatus.Disabled, Assert.Single((await handler.Handle(new ListToolsQuery(ProjectId: Guid.NewGuid()), default)).Tools).Status);
    }

    private sealed class ProjectTools(Guid? projectId = null, Guid? toolId = null) : IProjectToolRepository
    {
        public Task<IReadOnlyDictionary<Guid, ToolStatus>> ListStatusesAsync(
            Guid id,
            CancellationToken token) =>
            Task.FromResult<IReadOnlyDictionary<Guid, ToolStatus>>(id == projectId && toolId.HasValue
                ? new Dictionary<Guid, ToolStatus> { [toolId.Value] = ToolStatus.Active } : new Dictionary<Guid, ToolStatus>());
        public Task<ProjectTool?> GetTrackedAsync(
            Guid project,
            Guid tool,
            CancellationToken token) => throw new NotSupportedException();
        public Task RemoveForToolAsync(
            Guid tool,
            CancellationToken token) => throw new NotSupportedException();
        public void Add(ProjectTool tool) => throw new NotSupportedException();
    }

    private sealed class ServerRepository(IReadOnlyList<McpServer> servers) : IMcpServerRepository
    {
        public int ListCalls { get; private set; }
        public Task<IReadOnlyList<McpServer>> ListByStatusAsync(bool? enabled, CancellationToken token)
        {
            Assert.Null(enabled);
            ListCalls++;
            return Task.FromResult(servers);
        }
        public Task<string?> GetEndpointAsync(
            Guid id,
            CancellationToken token) => throw new NotSupportedException();
        public Task<McpServer?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<McpServer?> SingleOrDefaultAsync(
            Expression<Func<McpServer, bool>> predicate,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<McpServer>> ListAsync(
            int skip = 0,
            int take = 50,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(McpServer entity) => throw new NotSupportedException();
        public void Update(McpServer entity) => throw new NotSupportedException();
        public void Remove(McpServer entity) => throw new NotSupportedException();
    }

    private sealed class AgentRepository : IAgentRepository
    {
        public AgentSummary Summary { get; } = new(Guid.NewGuid(), "Engineer", "Engineering", AgentStatus.Active, null, null);
        public int ListCalls { get; private set; }
        public int SearchCalls { get; private set; }
        public string? LastQuery { get; private set; }
        public Task<IReadOnlyList<AgentSummary>> ListAsync(CancellationToken token)
        {
            ListCalls++;
            return Task.FromResult<IReadOnlyList<AgentSummary>>([Summary]);
        }
        public Task<IReadOnlyList<AgentSummary>> SearchAsync(string query, CancellationToken token)
        {
            SearchCalls++;
            LastQuery = query;
            return Task.FromResult<IReadOnlyList<AgentSummary>>([Summary]);
        }
        public Task<bool> ExistAllAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken token = default) => throw new NotSupportedException();
        public Task<bool> ArchiveActiveVersionAsync(
            AgentVersion? previous,
            CancellationToken token) => throw new NotSupportedException();
        public Task<Agent?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Agent?> SingleOrDefaultAsync(
            Expression<Func<Agent, bool>> predicate,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Agent>> ListAsync(
            int skip = 0,
            int take = 50,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(Agent entity) => throw new NotSupportedException();
        public void Update(Agent entity) => throw new NotSupportedException();
        public void Remove(Agent entity) => throw new NotSupportedException();
    }

    internal sealed class Repository(Tool tool, bool enabled = false) : IToolRepository
    {
        public async Task<IReadOnlyList<AuthorizedTool>> ListAuthorizedAsync(
            Guid agentId,
            Guid userId,
            CancellationToken token = default) =>
            (await ListAllowedNamesAsync(agentId, userId, ToolType.Native, token)).Count == 0
                ? [] : [new(tool.Id, tool.Name, tool.Description, tool.Type)];
        public async Task<bool> IsAuthorizedAsync(
            AuthorizedTool candidate,
            Guid agentId,
            Guid userId,
            CancellationToken token = default) =>
            (await ListAuthorizedAsync(agentId, userId, token)).Contains(candidate);

        public Guid? LastServerId { get; private set; }

        public Task<IReadOnlyList<Tool>> ListFilteredAsync(
            ToolType type,
            Guid? serverId,
            CancellationToken token)
        {
            LastServerId = serverId;
            return Task.FromResult<IReadOnlyList<Tool>>(
                tool.Type == type && (type != ToolType.Mcp || serverId is not null) ? [tool] : []);
        }

        public Task<IReadOnlyList<string>> ListAllowedNamesAsync(
            Guid agentId,
            Guid userId,
            ToolType type,
            CancellationToken token = default) =>
            Task.FromResult<IReadOnlyList<string>>(tool.Type == type && enabled
                && tool.IsActive && tool.IsAllowed(agentId) && userId != Guid.Empty && tool.UserPermissions.Any(p => p.Role == UserRole.Owner) ? [tool.Name] : []);
        public Task<IReadOnlyList<Tool>> ListTrackedByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken token = default) =>
            Task.FromResult<IReadOnlyList<Tool>>(tool.IsActive && ids.Contains(tool.Id) ? [tool] : []);
        public Task<IReadOnlyList<Tool>> ListAsync(CancellationToken token) => Task.FromResult<IReadOnlyList<Tool>>([tool]);
        public Task<Tool?> GetNativeByNameIncludingDeletedAsync(
            string name,
            CancellationToken token = default) => throw new NotSupportedException();
        public Task<Tool?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default) => Task.FromResult<Tool?>(id == tool.Id ? tool : null);
        public Task<Tool?> SingleOrDefaultAsync(
            Expression<Func<Tool, bool>> predicate,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Tool>> ListAsync(
            int skip = 0,
            int take = 50,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(Tool entity) => throw new NotSupportedException();
        public void Update(Tool entity) => throw new NotSupportedException();
        public void Remove(Tool entity) => throw new NotSupportedException();
    }
}
