using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Tools.Queries;
using YuMes.Application.ProjectTools.Commands;
using YuMes.Application.ProjectTools.Queries;
using YuMes.Application.Tools.Commands;
using YuMes.Application.Tools.Native.Commands;
using YuMes.Application.Tools.Native.Queries;
using YuMes.Domain.Enums;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
[Route("studio/tools")]
public sealed class ToolsController(ISender sender) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token, ToolType type = ToolType.Native, Guid? serverId = null, Guid? projectId = null)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(type)) return BadRequest();
        var project = await sender.Send(new GetProjectToolScopeQuery(projectId, User.IsInRole("Owner")), token);
        if (project is null && (projectId.HasValue || !User.IsInRole("Owner"))) return NotFound();
        ViewData["ToolProject"] = project;
        return View(await sender.Send(new ListToolsQuery(type, serverId, project?.Id, User.IsInRole("Owner")), token));
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpGet("native/available")]
    public async Task<IActionResult> AvailableNative(CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";
        return PartialView("Forms/_NativeToolForm", await sender.Send(new DiscoverNativeToolsQuery(), token));
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("native/register"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterNative(string[] selected, CancellationToken token)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (!await sender.Send(new RegisterNativeToolsCommand(selected ?? []), token))
            return Conflict("Tools are unavailable or already registered.");
        TempData["ToolNotice"] = "Native tools registered.";
        return Ok(new { redirect = Url.Action(nameof(Index), new { type = "Native" }) });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Profile(Guid id, CancellationToken token, Guid? projectId = null)
    {
        var project = await sender.Send(new GetProjectToolScopeQuery(projectId, User.IsInRole("Owner")), token);
        if (project is null && (projectId.HasValue || !User.IsInRole("Owner"))) return NotFound();
        ViewData["ToolProject"] = project;
        var profile = await sender.Send(new GetToolProfileQuery(id, project?.Id, User.IsInRole("Owner")), token);
        return profile is null ? NotFound() : View(profile);
    }
    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpGet("{id:guid}/agents/search")]
    public async Task<IActionResult> SearchAgents(Guid id, [FromQuery] string? query, CancellationToken token)
    {
        if (query?.Length > 100) return BadRequest();
        var matches = await sender.Send(new SearchToolAgentsQuery(id, query ?? ""), token);
        if (matches is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        return PartialView("_AgentSearchResults", matches);
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/permissions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Permissions(Guid id, [FromForm] Guid[] agentIds, CancellationToken token, Guid? projectId = null)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await sender.Send(new SetToolPermissionsCommand(id, agentIds ?? []), token);
        if (result == SetToolPermissionsResult.NotFound) return NotFound();
        if (result == SetToolPermissionsResult.Invalid) return BadRequest();
        if (result == SetToolPermissionsResult.Conflict) return Conflict("Permissions changed concurrently. Reload and retry.");
        TempData["ToolNotice"] = "Agent assignments saved.";
        return RedirectToAction(nameof(Profile), new { id, projectId });
    }
    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/user-permissions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UserPermissions(Guid id, [FromForm] UserRole[] roles, CancellationToken token, Guid? projectId = null)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await sender.Send(new SetToolUserPermissionsCommand(id, roles ?? []), token);
        if (result == SetToolPermissionsResult.NotFound) return NotFound();
        if (result == SetToolPermissionsResult.Invalid) return BadRequest();
        if (result == SetToolPermissionsResult.Conflict) return Conflict("Permissions changed concurrently. Reload and retry.");
        TempData["ToolNotice"] = "User permissions saved.";
        return RedirectToAction(nameof(Profile), new { id, projectId });
    }
    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/rename")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(Guid id, [FromForm] string? displayName, CancellationToken token, Guid? projectId = null)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await sender.Send(new RenameToolCommand(id, displayName), token);
        if (result == ToolManagementResult.NotFound) return NotFound();
        TempData["ToolNoticeError"] = result != ToolManagementResult.Saved;
        TempData["ToolNotice"] = result switch
        {
            ToolManagementResult.Saved => "Tool display name saved.",
            ToolManagementResult.Invalid => "Enter a valid display name.",
            _ => "Tool changed concurrently. Reload and retry."
        };
        return RedirectToAction(nameof(Profile), new { id, projectId });
    }

    [HttpPost("{id:guid}/manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(Guid id, [FromForm] ToolManagementAction? operation, [FromForm] string? confirmationName, CancellationToken token, Guid? projectId = null)
    {
        if (!ModelState.IsValid || operation is null) return BadRequest();
        ToolManagementResult result;
        if (operation == ToolManagementAction.Delete)
        {
            if (!User.IsInRole("Owner")) return Forbid();
            result = await sender.Send(new ManageToolCommand(id, operation.Value, confirmationName), token);
        }
        else
        {
            // Require the project selected when rendering the confirmation dialog.
            if (projectId is not Guid project) return BadRequest();
            result = await sender.Send(new SetProjectToolStatusCommand(project, id, operation.Value,
                confirmationName, User.IsInRole("Owner")), token);
        }
        if (result == ToolManagementResult.NotFound) return NotFound();
        if (result == ToolManagementResult.Invalid) return BadRequest();
        if (result == ToolManagementResult.Conflict) return Conflict("Tool changed concurrently. Reload and retry.");
        if (result == ToolManagementResult.ConfirmationMismatch)
        {
            TempData["ToolNotice"] = "The name must match the tool’s current display name exactly.";
            TempData["ToolNoticeError"] = true;
            return RedirectToAction(nameof(Profile), new { id, projectId });
        }
        TempData["ToolNotice"] = operation.Value switch
        {
            ToolManagementAction.Enable => "Tool enabled.",
            ToolManagementAction.Disable => "Tool disabled.",
            _ => "Tool deleted."
        };
        return operation == ToolManagementAction.Delete ? RedirectToAction(nameof(Index), new { projectId }) : RedirectToAction(nameof(Profile), new { id, projectId });
    }
}
