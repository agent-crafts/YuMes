using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.ProjectMcpServers.Commands;
using YuMes.Application.ProjectMcpServers.Queries;
using YuMes.Application.ProjectMcpServers.Models;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
[Route("projects/{projectId:guid}/integrations")]
[AutoValidateAntiforgeryToken]
public sealed class ProjectMcpServersController(ISender sender) : Controller
{
    private bool IsOwner => User.IsInRole("Owner");

    [HttpGet]
    public async Task<IActionResult> Index(Guid projectId, CancellationToken token)
    {
        var result = await sender.Send(new ListProjectMcpServersQuery(projectId, IsOwner), token);
        return result is null ? NotFound() : View(new ProjectMcpServerListModel(result.ProjectId, result.ProjectName, result.Items));
    }

    [HttpGet("{serverId:guid}")]
    public async Task<IActionResult> Profile(Guid projectId, Guid serverId, CancellationToken token)
    {
        if (!await sender.Send(new CanManageProjectMcpServersQuery(projectId, IsOwner), token)) return NotFound();
        return RedirectToAction("Profile", "McpServers", new { id = serverId, projectId });
    }

    [HttpPost("{serverId:guid}")]
    public async Task<IActionResult> Save(Guid projectId, Guid serverId, bool enabled, string? settings, CancellationToken token)
    {
        var result = await sender.Send(new SaveProjectMcpServerCommand(projectId, serverId, IsOwner, enabled, settings, ModelState.IsValid), token);
        return ConfigurationResponse(projectId, serverId, result);
    }

    [HttpPost("{serverId:guid}/test")]
    public async Task<IActionResult> Test(Guid projectId, Guid serverId, CancellationToken token)
    {
        var result = await sender.Send(new TestProjectMcpConnectionCommand(projectId, serverId, IsOwner), token);
        if (result.NotFound) return NotFound();
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return Ok(new { success = result.Success, message = result.Message });
        return ConfigurationResponse(projectId, serverId, result);
    }

    [HttpPost("{serverId:guid}/credential")]
    public async Task<IActionResult> Credential(Guid projectId, Guid serverId, string? bearerToken,
        string? username, string? password, string? apiKeyHeader, string? apiKey,
        DateOnly? expirationDate, bool remove, CancellationToken token)
    {
        var result = remove
            ? await sender.Send(new RemoveProjectMcpCredentialCommand(projectId, serverId, IsOwner, ModelState.IsValid), token)
            : await sender.Send(new SaveProjectMcpCredentialCommand(projectId, serverId, IsOwner,
                bearerToken, username, password, apiKeyHeader, apiKey, expirationDate, ModelState.IsValid), token);
        return ConfigurationResponse(projectId, serverId, result);
    }

    private IActionResult ConfigurationResponse(Guid projectId, Guid serverId, ProjectMcpOperationResult result)
    {
        if (result.NotFound) return NotFound();
        TempData["ProjectMcpServerCredentialNoticeError"] = !result.Success;
        TempData["ProjectMcpServerCredentialNotice"] = result.Message;
        return RedirectToAction("Profile", "McpServers", new { id = serverId, projectId, tab = "configurations" });
    }
}
