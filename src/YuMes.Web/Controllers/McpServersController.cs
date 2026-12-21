using YuMes.Application.ProjectMcpServers.Commands;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.McpServers.Commands;
using YuMes.Application.McpServers.Models;
using YuMes.Application.Tools.Mcp.Commands;
using YuMes.Application.Tools.Commands;
using YuMes.Application.McpServers.Queries;
using YuMes.Domain.Enums;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
[Route("studio/integration")]
public sealed class McpServersController(
    ISender sender,
    McpRegistrationTicketProtector registrationTickets,
    ILogger<McpServersController> logger) : Controller
{
    private const string DiscoveryForm = "~/Views/McpServers/Forms/_McpDiscoveryForm.cshtml";
    private const string ToolForm = "~/Views/McpServers/Forms/_McpToolForm.cshtml";
    private const string ButtonLoadingReturn = "McpButtonLoadingReturn";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token, bool? enabled = null)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var result = await sender.Send(new GetIntegrationCatalogQuery(User.IsInRole("Owner"), enabled), token);
        ViewData["ProjectId"] = result.ProjectId;
        ViewData["IntegrationStatuses"] = result.Statuses;
        ViewData["IntegrationCredentials"] = result.Configurations;
        ViewData["EnabledFilter"] = enabled;
        return View(result.Servers);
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

        if (ModelState.IsValid)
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

        if (!ModelState.IsValid) return BadRequest();
        ViewData["AuthenticationType"] = authenticationType;

        var result = await sender.Send(new DiscoverRegistrationToolsQuery(name, endpoint, authenticationType,
            new McpCredentialInput(bearerToken, username, password, apiKeyHeader, apiKey), expirationDate), token);
        if (result.Invalid) return BadRequest();
        if (result.Connection is not null)
        {
            try
            {
                ViewData["PendingConnection"] = registrationTickets.Protect(User, PendingMcpConnection.FromApplicationConnection(result.Connection));
                return PartialView(DiscoveryForm, result.Tools);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("MCP registration ticket creation failed: {ErrorType}", ex.GetType().Name);
            }
        }

        ViewData["Error"] = "Discovery failed. Check that the integration endpoint is reachable over public HTTPS (port 443) and supports Streamable HTTP.";
        return PartialView(ToolForm);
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
            var result = await sender.Send(new ImportDiscoveredMcpServerCommand(name, endpoint, selected ?? [],
                pending?.ToApplicationConnection()), token);
            if (result == IntegrationManagementResult.Invalid) return BadRequest();

            if (result == IntegrationManagementResult.Saved)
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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Profile(Guid id, CancellationToken token, Guid? projectId = null)
    {
        var profile = await sender.Send(new GetIntegrationProfileQuery(id, projectId, User.IsInRole("Owner")), token);
        if (profile is null) return NotFound();

        ViewData["SkipInitialPageLoader"] = Guid.TryParse(TempData[ButtonLoadingReturn]?.ToString(), out var target) &&
            target == id;
        ApplyProfile(profile);
        return View(profile.Server);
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

        var profile = await sender.Send(new GetIntegrationProfileQuery(id, null, User.IsInRole("Owner")), token);
        if (profile is null)
            return NotFound();

        ViewData["EditFields"] = new McpIntegrationFieldsModel("edit-mcp", name, endpoint, authenticationType, icon);
        ViewData["EditError"] = result switch
        {
            UpdateMcpServerResult.EndpointInUse => "Remove imported tools before changing the endpoint.",
            UpdateMcpServerResult.DuplicateEndpoint => "This endpoint is already registered.",
            UpdateMcpServerResult.PersistenceConflict => "Integration changed concurrently. Review the settings and try again.",
            _ => "Check the name, HTTPS endpoint on port 443, authentication type and brand icon."
        };
        ApplyProfile(profile);
        return View(nameof(Profile), profile.Server);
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
        var result = await sender.Send(new DiscoverIntegrationToolsQuery(id, projectId, User.IsInRole("Owner")), token);
        if (result is null) return NotFound();
        ApplyProfile(result.Profile);
        ViewData["SelectedTab"] = "Tools";
        if (result.Tools is not null)
            ViewData["DiscoveredTools"] = result.Tools;
        else
            ViewData["DiscoveryError"] = result.Error;

        if (IsInlineAction) return PartialView("~/Views/McpServers/_ToolsPanel.cshtml", result.Profile.Server);
        return View(nameof(Profile), result.Profile.Server);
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
            var imported = await sender.Send(new ImportIntegrationToolsCommand(id, selected ?? [], projectId, User.IsInRole("Owner")), token);
            if (IsInlineAction)
            {
                if (!imported) return BadRequest();
                var profile = await sender.Send(new GetIntegrationProfileQuery(id, projectId, User.IsInRole("Owner")), token);
                if (profile is null) return NotFound();
                ApplyProfile(profile);
                ViewData["ImportNotice"] = "Tools imported.";
                return PartialView("~/Views/McpServers/_ToolsPanel.cshtml", profile.Server);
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
        if (!ModelState.IsValid || operation is null) return BadRequest();
        var result = await sender.Send(new ManageScopedToolCommand(toolId, operation.Value, confirmationName,
            projectId, User.IsInRole("Owner"), id), token);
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
        var result = await sender.Send(new SetProjectMcpServerStatusCommand(projectId, id, User.IsInRole("Owner"),
            enabled, confirmationName, ModelState.IsValid), token);
        if (result == IntegrationManagementResult.NotFound) return NotFound();
        if (result == IntegrationManagementResult.Invalid) return BadRequest();
        if (result != IntegrationManagementResult.Saved)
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
        var result = await sender.Send(new DeleteMcpServerCommand(id, confirmationName), token);
        if (result == IntegrationManagementResult.NotFound) return NotFound();
        if (result == IntegrationManagementResult.Invalid) return BadRequest();
        if (result != IntegrationManagementResult.Saved)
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
        var result = await sender.Send(new TestIntegrationConnectionCommand(id, projectId, User.IsInRole("Owner"), temporary,
            new McpCredentialInput(bearerToken, username, password, apiKeyHeader, apiKey)), token);
        if (result.Result.NotFound) return NotFound();
        if (IsInlineAction) return Ok(new { success = result.Result.Success, message = result.Result.Message });

        TempData["McpNotice"] = result.Result.Message;
        TempData["McpNoticeSuccess"] = result.Result.Success;
        if (!result.ProjectTest) TempData[ButtonLoadingReturn] = id.ToString("D");
        return RedirectToAction(nameof(Profile), new { id, projectId = result.ProjectId, tab = "playground" });
    }

    private bool IsInlineAction => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    private void ApplyProfile(IntegrationProfile profile)
    {
        ViewData["ToolSyncAvailability"] = profile.SyncAvailability;
        if (profile.Project is not null)
        {
            ViewData["SelectedProjectIntegration"] = profile.Integration;
            ViewData["SelectedProjectId"] = profile.Project.Id;
            ViewData["ToolProject"] = profile.Project;
        }
        if (profile.ProjectToolStatuses is not null)
        {
            ViewData["RemoteTools"] = profile.RemoteTools;
            ViewData["ToolDetails"] = profile.ToolDetails;
            ViewData["ProjectToolStatuses"] = profile.ProjectToolStatuses;
        }
    }

    private void SetToolNotice(bool succeeded, string message)
    {
        TempData["McpToolsNoticeError"] = !succeeded;
        TempData["McpToolsNotice"] = message;
    }
}
