using YuMes.Application.ProjectMcpServers.Queries;
using YuMes.Application.ProjectMcpServers.Commands;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.McpServers.Commands;
using YuMes.Application.Tools.Mcp.Commands;
using YuMes.Application.Tools.Commands;
using YuMes.Application.ProjectTools.Commands;
using YuMes.Application.ProjectTools.Queries;
using YuMes.Application.McpServers.Queries;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Catalogs;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
[Route("studio/integration")]
public sealed class McpServersController(
    ISender sender,
    McpRegistrationTicketProtector registrationTickets,
    ILogger<McpServersController> logger, YuMes.Domain.Services.IApplicationContext application) : Controller
{
    private const string DiscoveryForm = "~/Views/McpServers/Forms/_McpDiscoveryForm.cshtml";
    private const string ToolForm = "~/Views/McpServers/Forms/_McpToolForm.cshtml";
    private const string ButtonLoadingReturn = "McpButtonLoadingReturn";

    [HttpGet]
    public async Task<IActionResult> Index([FromServices] YuMes.Application.McpServers.Queries.ListMcpServersHandler handler, CancellationToken token, bool? enabled = null)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var servers = await handler.HandleAsync(token);
        var projectId = application.ProjectId;
        if (projectId.HasValue && !await CanManageProjectAsync(projectId.Value, token)) projectId = null;
        var configurations = projectId is Guid id
            ? ((await sender.Send(new ListProjectMcpServersQuery(id, User.IsInRole("Owner")), token))?.Items ?? []).ToDictionary(x => x.ServerId)
            : new Dictionary<Guid, YuMes.Domain.Repositories.ProjectMcpServerItem>();
        ViewData["ProjectId"] = projectId;
        ViewData["IntegrationStatuses"] = configurations.ToDictionary(x => x.Key, x => x.Value.IsEnabled);
        ViewData["IntegrationCredentials"] = configurations;
        ViewData["EnabledFilter"] = enabled;
        return View(projectId.HasValue && enabled.HasValue
            ? servers.Where(s => (configurations.GetValueOrDefault(s.Id)?.IsEnabled ?? false) == enabled.Value).ToArray()
            : servers);
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpGet("connect")]
    public IActionResult Connect() => RedirectToAction(nameof(Index));

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("register"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string name, string endpoint,
        McpAuthenticationType authenticationType, string icon, CancellationToken token)
    {
        ViewData["Name"] = name;
        ViewData["Endpoint"] = endpoint;
        ViewData["AuthenticationType"] = authenticationType;
        ViewData["Icon"] = icon;

        if (ModelState.IsValid &&
            !string.IsNullOrWhiteSpace(name) && name.Length <= McpServer.NameLimit &&
            !string.IsNullOrWhiteSpace(endpoint) && endpoint.Length <= McpServer.EndpointLimit &&
            Enum.IsDefined(authenticationType) && McpServerIcons.IsBrand(icon))
        {
            var id = await sender.Send(new RegisterMcpServerCommand(name, endpoint, authenticationType, icon), token);
            if (id is { } serverId)
            {
                SetToolNotice(true, "Integration added.");
                return Ok(new { redirect = Url.Action(nameof(Profile), new { id = serverId }) });
            }
        }

        ViewData["Error"] = "Unable to add integration. Check the name, HTTPS endpoint on port 443, authentication type and choose a brand icon. The endpoint may already be registered.";
        return PartialView("~/Views/McpServers/Forms/_McpRegistrationForm.cshtml");
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("discover"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Discover(
        string name,
        string endpoint,
        CancellationToken token,
        bool dialog = false,
        McpAuthenticationType authenticationType = McpAuthenticationType.None,
        string? bearerToken = null,
        DateOnly? expirationDate = null,
        string? username = null, string? password = null,
        string? apiKeyHeader = null, string? apiKey = null)
    {
        ViewData["Name"] = name;
        ViewData["Endpoint"] = endpoint;

        if (!ModelState.IsValid ||
            string.IsNullOrWhiteSpace(name) || name.Length > McpServer.NameLimit ||
            string.IsNullOrWhiteSpace(endpoint) || endpoint.Length > McpServer.EndpointLimit)
            return BadRequest();

        ViewData["AuthenticationType"] = authenticationType;

        try
        {
            var expiresAtUtc = ToExpirationUtc(expirationDate);
            var pending = new PendingMcpConnection(name, endpoint, authenticationType, bearerToken, expiresAtUtc)
            { Username = username, Password = password, ApiKeyHeader = apiKeyHeader, ApiKey = apiKey };
            var discovered = await sender.Send(
                new DiscoverMcpToolsQuery(endpoint, authenticationType, bearerToken, expiresAtUtc)
                { Credential = pending.CreateCredential() }, token);

            ViewData["PendingConnection"] = registrationTickets.Protect(User, pending);

            return PartialView(DiscoveryForm, discovered);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP discovery failed: {ErrorType}", ex.GetType().Name);
            ViewData["Error"] = "Discovery failed. Check that the integration endpoint is reachable over public HTTPS (port 443) and supports Streamable HTTP.";

            return PartialView(ToolForm);
        }
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("import"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(
        string name,
        string endpoint,
        string[] selected,
        CancellationToken token,
        bool dialog = false,
        bool fromServers = false,
        string? pendingConnection = null)
    {
        if (!ModelState.IsValid ||
            string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(endpoint) ||
            string.IsNullOrEmpty(pendingConnection))
            return BadRequest();

        try
        {
            var pending = registrationTickets.Unprotect(User, pendingConnection);
            if (pending is null || pending.Name != name || pending.Endpoint != endpoint)
                return BadRequest();

            var imported = await sender.Send(new ImportMcpServerCommand(name, endpoint, selected ?? [],
                pending.AuthenticationType, pending.BearerToken, pending.ExpiresAtUtc) { Credential = pending.CreateCredential() }, token);

            if (imported)
            {
                if (!dialog)
                    return RedirectToAction(nameof(Index));

                var redirect = fromServers
                    ? Url.Action(nameof(Index))
                    : Url.Action("Index", "Tools", new { type = "Mcp" });

                return Ok(new { redirect });
            }
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP import failed: {ErrorType}", ex.GetType().Name);
        }

        ViewData["Name"] = name;
        ViewData["Endpoint"] = endpoint;
        ViewData["Error"] = "Import failed. Discover again and check for duplicate integrations or invalid metadata.";

        return PartialView(ToolForm);
    }

    private async Task<bool> CanManageProjectAsync(Guid projectId, CancellationToken token)
    {
        if (User.IsInRole("Owner"))
            return await HttpContext.RequestServices.GetRequiredService<YuMes.Application.Projects.Queries.GetProjectHandler>().HandleAsync(projectId, token) is not null;
        return application.UserId is Guid userId &&
            await HttpContext.RequestServices.GetRequiredService<YuMes.Application.Projects.Queries.CheckProjectManagementHandler>()
                .HandleAsync(projectId, userId, token);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Profile(Guid id, CancellationToken token, Guid? projectId = null)
    {
        var server = await sender.Send(new GetMcpServerQuery(id), token);
        if (server is null)
            return NotFound();

        ViewData["SkipInitialPageLoader"] = Guid.TryParse(TempData[ButtonLoadingReturn]?.ToString(), out var target) &&
            target == id;

        if (!await PopulateProfileProjectAsync(id, projectId, token)) return NotFound();
        if (User.IsInRole("Owner") || ViewData["SelectedProjectId"] is Guid)
            await PopulateToolCatalogAsync(id, token);
        return View(server);
    }

    private async Task<bool> PopulateProfileProjectAsync(Guid id, Guid? projectId, CancellationToken token)
    {
        var project = await sender.Send(new GetProjectToolScopeQuery(projectId, User.IsInRole("Owner")), token);
        if (project is not null)
        {
            ViewData["SelectedProjectIntegration"] = await sender.Send(new GetProjectMcpServerQuery(project.Id, id, User.IsInRole("Owner")), token);
            ViewData["SelectedProjectId"] = project.Id;
            ViewData["ToolProject"] = project;
        }
        else if (projectId.HasValue && !User.IsInRole("Owner")) return false;
        return true;
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, string name, string endpoint,
        McpAuthenticationType authenticationType, string icon, CancellationToken token)
    {
        var result = ModelState.IsValid
            ? await sender.Send(new UpdateMcpServerCommand(id, name, endpoint, authenticationType, icon), token)
            : UpdateMcpServerResult.InvalidSettings;

        if (result == UpdateMcpServerResult.Success)
        {
            SetToolNotice(true, "Integration updated.");
            return RedirectToAction(nameof(Profile), new { id });
        }

        var server = await sender.Send(new GetMcpServerQuery(id), token);
        if (server is null)
            return NotFound();

        ViewData["EditFields"] = new McpIntegrationFieldsModel("edit-mcp", name, endpoint, authenticationType, icon);
        ViewData["EditError"] = result switch
        {
            UpdateMcpServerResult.EndpointInUse => "Remove imported tools before changing the endpoint.",
            UpdateMcpServerResult.DuplicateEndpoint => "This endpoint is already registered.",
            UpdateMcpServerResult.PersistenceConflict => "Integration changed concurrently. Review the settings and try again.",
            _ => "Check the name, HTTPS endpoint on port 443, authentication type and brand icon."
        };
        await PopulateProfileProjectAsync(id, null, token);
        await PopulateToolCatalogAsync(id, token);
        return View(nameof(Profile), server);
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpGet("{id:guid}/tools")]
    public async Task<IActionResult> CatalogTools(Guid id, CancellationToken token, Guid? projectId = null)
    {
        var server = await sender.Send(new GetMcpServerQuery(id), token);
        if (server is null) return NotFound();
        return RedirectToAction(nameof(Profile), new { id, projectId, tab = "tools" });
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/discover-tools"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DiscoverTools(Guid id, CancellationToken token, Guid? projectId = null)
    {
        var server = await sender.Send(new GetMcpServerQuery(id), token);
        if (server is null)
            return NotFound();

        await PopulateProfileProjectAsync(id, projectId, token);
        await PopulateToolCatalogAsync(id, token);
        ViewData["SelectedTab"] = "Tools";

        try
        {
            ViewData["DiscoveredTools"] = await sender.Send(new DiscoverMcpServerToolsQuery(server), token);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP tool discovery failed: {ErrorType}", ex.GetType().Name);
            ViewData["DiscoveryError"] = "Discovery failed. Check connectivity and try again.";
        }

        if (IsInlineAction) return PartialView("~/Views/McpServers/_ToolsPanel.cshtml", server);
        return View(nameof(Profile), server);
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/add-tools"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTools(Guid id, string[] selected, CancellationToken token, Guid? projectId = null)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        const string failureMessage = "Import failed. Discover again and retry.";

        try
        {
            var imported = await sender.Send(new AddMcpServerToolsCommand(id, selected ?? []), token);
            if (IsInlineAction)
            {
                if (!imported) return BadRequest();
                var server = await sender.Send(new GetMcpServerQuery(id), token);
                if (server is null) return NotFound();
                await PopulateProfileProjectAsync(id, projectId, token);
                await PopulateToolCatalogAsync(id, token);
                ViewData["ImportNotice"] = "Tools imported.";
                return PartialView("~/Views/McpServers/_ToolsPanel.cshtml", server);
            }
            SetToolNotice(imported, imported ? "Tools imported." : failureMessage);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP tool import failed: {ErrorType}", ex.GetType().Name);
            if (IsInlineAction) return BadRequest();
            SetToolNotice(false, failureMessage);
        }

        return RedirectToAction(nameof(Profile), new { id, projectId, tab = "tools" });
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/remove-tool"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveTool(Guid id, Guid toolId, string confirmationName, CancellationToken token, Guid? projectId = null)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var deleted = await sender.Send(new RemoveMcpServerToolCommand(id, toolId, confirmationName), token);
        SetToolNotice(deleted, deleted ? "Tool deleted." : "Unable to delete tool. Check the exact name and try again.");

        return RedirectToAction(nameof(Profile), new { id, projectId, tab = "tools" });
    }

    [HttpPost("{id:guid}/tool-status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToolStatus(Guid id, Guid toolId, ToolManagementAction? operation,
        string confirmationName, CancellationToken token, Guid? projectId = null)
    {
        if (!ModelState.IsValid || operation is not (ToolManagementAction.Enable or ToolManagementAction.Disable))
            return BadRequest();

        if (projectId is not Guid project) return BadRequest();
        var result = await sender.Send(new SetProjectToolStatusCommand(project, toolId, operation.Value,
            confirmationName, User.IsInRole("Owner"), id), token);
        if (result == ToolManagementResult.NotFound) return NotFound();
        if (result == ToolManagementResult.Invalid) return BadRequest();
        if (result == ToolManagementResult.Conflict) return Conflict("Tool changed concurrently. Reload and retry.");

        SetToolNotice(result == ToolManagementResult.Saved, result == ToolManagementResult.Saved
            ? (operation == ToolManagementAction.Enable ? "Tool enabled." : "Tool disabled.")
            : "The name must match the tool’s current display name exactly.");
        return RedirectToAction(nameof(Profile), new { id, projectId, tab = "tools" });
    }

    [HttpPost("{id:guid}/project-status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ProjectStatus(Guid id, Guid projectId, bool enabled, string confirmationName, CancellationToken token)
    {
        if (!await CanManageProjectAsync(projectId, token)) return NotFound();
        var item = await sender.Send(new GetProjectMcpServerQuery(projectId, id, User.IsInRole("Owner")), token);
        if (item is null) return NotFound();
        if (!string.Equals(item.Name, confirmationName, StringComparison.Ordinal)) return BadRequest();
        var result = await sender.Send(new SaveProjectMcpServerCommand(projectId, id, User.IsInRole("Owner"), enabled, item.Settings, ModelState.IsValid), token);
        if (!result.Success)
        {
            SetToolNotice(false, "Unable to update integration availability.");
            return RedirectToAction(nameof(Profile), new { id, projectId });
        }
        SetToolNotice(true, enabled ? "Integration enabled." : "Integration disabled.");
        return RedirectToAction(nameof(Profile), new { id, projectId });
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, string confirmationName, CancellationToken token)
    {
        var server = await sender.Send(new GetMcpServerQuery(id), token);
        if (server is null) return NotFound();
        if (!string.Equals(server.Name, confirmationName, StringComparison.Ordinal)) return BadRequest();
        if (!await sender.Send(new DeleteMcpServerCommand(id), token))
        {
            SetToolNotice(false, "Unable to delete integration.");
            return RedirectToAction(nameof(Profile), new { id });
        }
        SetToolNotice(true, "Integration deleted.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/test"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Test(Guid id, CancellationToken token, Guid? projectId = null, bool temporary = false, string? bearerToken = null, string? username = null, string? password = null, string? apiKeyHeader = null, string? apiKey = null)
    {
        var server = await sender.Send(new GetMcpServerQuery(id), token);
        if (server is null)
            return NotFound();

        if (!User.IsInRole("Owner"))
        {
            projectId ??= application.ProjectId;
            if (!projectId.HasValue || !await CanManageProjectAsync(projectId.Value, token)) return NotFound();
            if (!temporary) return await TestProjectConnectionAsync(id, projectId.Value, token);
        }

        try
        {
            var pending = new PendingMcpConnection("", server.Endpoint, server.AuthenticationType, bearerToken, null)
            { Username = username, Password = password, ApiKeyHeader = apiKeyHeader, ApiKey = apiKey };
            var discovered = temporary
                ? await sender.Send(new DiscoverMcpToolsQuery(server.Endpoint, server.AuthenticationType, bearerToken, null)
                    { Credential = pending.CreateCredential() }, token)
                : await sender.Send(new DiscoverMcpServerToolsQuery(server), token);

            if (IsInlineAction) return Ok(new { success = true, message = $"{discovered.Count} tools discovered." });
            TempData["McpNotice"] = $"{discovered.Count} tools discovered.";
            TempData["McpNoticeSuccess"] = true;
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP connection test failed: {ErrorType}", ex.GetType().Name);
            var message = ex is UnauthorizedAccessException
                ? "The stored credential is unavailable, expired or unauthorized. Check the authentication settings."
                : "Check the integration endpoint, authentication settings and connectivity, then try again.";
            if (IsInlineAction) return Ok(new { success = false, message });
            TempData["McpNotice"] = message;
            TempData["McpNoticeSuccess"] = false;
        }

        TempData[ButtonLoadingReturn] = id.ToString("D");
        return RedirectToAction(nameof(Profile), new { id, projectId, tab = "playground" });
    }

    private async Task<IActionResult> TestProjectConnectionAsync(Guid id, Guid projectId, CancellationToken token)
    {
        var result = await sender.Send(new YuMes.Application.ProjectMcpServers.Commands.TestProjectMcpConnectionCommand(
            projectId, id, User.IsInRole("Owner")), token);
        if (result.NotFound) return NotFound();
        if (IsInlineAction) return Ok(new { success = result.Success, message = result.Message });
        TempData["McpNotice"] = result.Message;
        TempData["McpNoticeSuccess"] = result.Success;
        return RedirectToAction(nameof(Profile), new { id, projectId, tab = "playground" });
    }

    private bool IsInlineAction => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    private IActionResult RedirectAfterButtonAction(Guid id)
    {
        TempData[ButtonLoadingReturn] = id.ToString("D");
        return RedirectToAction(nameof(Profile), new { id });
    }

    private async Task PopulateToolCatalogAsync(Guid id, CancellationToken token)
    {
        var catalog = await sender.Send(new ListMcpServerToolsQuery(id), token);

        ViewData["RemoteTools"] = catalog.Select(row => row.RemoteTool).ToArray();
        ViewData["ToolDetails"] = catalog.Select(row => row.Detail).ToArray();
        ViewData["ProjectToolStatuses"] = ViewData["SelectedProjectId"] is Guid project
            ? await sender.Send(new ListProjectToolStatusesQuery(project, User.IsInRole("Owner")), token)
            : new Dictionary<Guid, ToolStatus>();
    }

    private void SetToolNotice(bool succeeded, string message)
    {
        TempData["McpToolsNoticeError"] = !succeeded;
        TempData["McpToolsNotice"] = message;
    }

    private static DateTimeOffset? ToExpirationUtc(DateOnly? date) =>
        date is { } value ? new DateTimeOffset(value.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero) : null;
}
