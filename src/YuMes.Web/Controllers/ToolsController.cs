using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Tools.Queries;
using YuMes.Application.Tools.Commands;
using YuMes.Application.McpServers.Queries;
using YuMes.Application.Tools.Native.Commands;
using YuMes.Application.Tools.Native.Queries;
using YuMes.Application.Agents.Queries;
using YuMes.Domain.Enums;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
[Route("studio/tools")]
public sealed class ToolsController(ListToolsHandler listTools, GetToolHandler getTool, SetToolPermissionsHandler setPermissions, ListAgentsHandler listAgents, SetToolUserPermissionsHandler setUserPermissions, ManageToolHandler manageTool, RenameToolHandler renameTool, ListMcpServersHandler listMcpServers, DiscoverNativeToolsHandler discoverNativeTools, RegisterNativeToolsHandler registerNativeTools) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token, ToolType type = ToolType.Native, Guid? serverId = null)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(type)) return BadRequest();
        var servers = type == ToolType.Mcp
            ? (await listMcpServers.HandleAsync(token)).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.Id).ToArray()
            : [];
        var selected = servers.FirstOrDefault(s => s.Id == serverId) ?? servers.FirstOrDefault();
        ViewData["ToolType"] = type;
        ViewData["McpServers"] = servers;
        ViewData["SelectedServer"] = selected;
        return View(await listTools.HandleFilteredAsync(type, selected?.Id, token));
    }

    [HttpGet("native/available")]
    public async Task<IActionResult> AvailableNative(CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";
        return PartialView("Forms/_NativeToolForm", await discoverNativeTools.HandleAsync(token));
    }

    [HttpPost("native/register"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterNative(string[] selected, CancellationToken token)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (!await registerNativeTools.HandleAsync(selected ?? [], token))
            return Conflict("Tools are unavailable or already registered.");
        TempData["ToolNotice"] = "Native tools registered.";
        return Ok(new { redirect = Url.Action(nameof(Index), new { type = "Native" }) });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Profile(Guid id, CancellationToken token)
    {
        var tool = await getTool.HandleAsync(id, token);
        if (tool is null) return NotFound();
        ViewData["AvailableAgents"] = await listAgents.HandleAsync(token);
        return View(tool);
    }
    [HttpGet("{id:guid}/agents/search")]
    public async Task<IActionResult> SearchAgents(Guid id, [FromQuery] string? query, CancellationToken token)
    {
        if (query?.Length > 100) return BadRequest();
        if (await getTool.HandleAsync(id, token) is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        var matches = await listAgents.SearchAsync(query ?? "", token);
        return PartialView("_AgentSearchResults", matches);
    }

    [HttpPost("{id:guid}/permissions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Permissions(Guid id, [FromForm] Guid[] agentIds, CancellationToken token)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await setPermissions.HandleAsync(id, agentIds ?? [], token);
        if (result == SetToolPermissionsResult.NotFound) return NotFound();
        if (result == SetToolPermissionsResult.Invalid) return BadRequest();
        if (result == SetToolPermissionsResult.Conflict) return Conflict("Permissions changed concurrently. Reload and retry.");
        TempData["ToolNotice"] = "Agent assignments saved.";
        return RedirectToAction(nameof(Profile), new { id });
    }
    [HttpPost("{id:guid}/user-permissions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UserPermissions(Guid id, [FromForm] UserRole[] roles, CancellationToken token)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await setUserPermissions.HandleAsync(id, roles ?? [], token);
        if (result == SetToolPermissionsResult.NotFound) return NotFound();
        if (result == SetToolPermissionsResult.Invalid) return BadRequest();
        if (result == SetToolPermissionsResult.Conflict) return Conflict("Permissions changed concurrently. Reload and retry.");
        TempData["ToolNotice"] = "User permissions saved.";
        return RedirectToAction(nameof(Profile), new { id });
    }
    [HttpPost("{id:guid}/rename")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(Guid id, [FromForm] string? displayName, CancellationToken token)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await renameTool.HandleAsync(id, displayName, token);
        if (result == ToolManagementResult.NotFound) return NotFound();
        TempData["ToolNoticeError"] = result != ToolManagementResult.Saved;
        TempData["ToolNotice"] = result switch
        {
            ToolManagementResult.Saved => "Tool display name saved.",
            ToolManagementResult.Invalid => "Enter a valid display name.",
            _ => "Tool changed concurrently. Reload and retry."
        };
        return RedirectToAction(nameof(Profile), new { id });
    }

    [HttpPost("{id:guid}/manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(Guid id, [FromForm] ToolManagementAction? operation, [FromForm] string? confirmationName, CancellationToken token)
    {
        if (!ModelState.IsValid || operation is null) return BadRequest();
        var result = await manageTool.HandleAsync(id, operation.Value, confirmationName, token);
        if (result == ToolManagementResult.NotFound) return NotFound();
        if (result == ToolManagementResult.Invalid) return BadRequest();
        if (result == ToolManagementResult.Conflict) return Conflict("Tool changed concurrently. Reload and retry.");
        if (result == ToolManagementResult.ConfirmationMismatch)
        {
            TempData["ToolNotice"] = "The name must match the tool’s current display name exactly.";
            TempData["ToolNoticeError"] = true;
            return RedirectToAction(nameof(Profile), new { id });
        }
        TempData["ToolNotice"] = operation.Value switch
        {
            ToolManagementAction.Enable => "Tool enabled.",
            ToolManagementAction.Disable => "Tool disabled.",
            _ => "Tool deleted."
        };
        return operation == ToolManagementAction.Delete ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Profile), new { id });
    }
}
