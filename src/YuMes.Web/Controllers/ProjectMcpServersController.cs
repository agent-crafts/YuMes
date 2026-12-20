using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.ProjectMcpServers;
using YuMes.Application.Projects.Queries;
using YuMes.Domain.Services;
using YuMes.Domain.Enums;
using YuMes.Web.Authentication;
using YuMes.Web.ViewModels;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
[Route("projects/{projectId:guid}/integrations")]
[AutoValidateAntiforgeryToken]
public sealed class ProjectMcpServersController(IApplicationContext application,
    CheckProjectManagementHandler assignment, GetProjectHandler projects, ProjectMcpServerHandler integrations, ProjectMcpServerCredentialHandler credentials) : Controller
{
    private async Task<bool> CanManageAsync(Guid projectId, CancellationToken token) =>
        (User.IsInRole("Owner") || application.UserId is Guid userId &&
            await assignment.HandleAsync(projectId, userId, token)) &&
        await projects.HandleAsync(projectId, token) is not null;

    [HttpGet]
    public async Task<IActionResult> Index(Guid projectId, CancellationToken token)
    {
        if (!await CanManageAsync(projectId, token)) return NotFound();
        var project = (await projects.HandleAsync(projectId, token))!;
        return View(new ProjectMcpServerListModel(project.Id, project.Name, await integrations.ListAsync(projectId, token)));
    }

    [HttpGet("{serverId:guid}")]
    public async Task<IActionResult> Profile(Guid projectId, Guid serverId, CancellationToken token)
    {
        if (!await CanManageAsync(projectId, token)) return NotFound();
        return RedirectToAction("Profile", "McpServers", new { id = serverId, projectId });
    }

    [HttpPost("{serverId:guid}")]
    public async Task<IActionResult> Save(Guid projectId, Guid serverId, bool enabled, string? settings, CancellationToken token)
    {
        if (!await CanManageAsync(projectId, token)) return NotFound();
        var item = await integrations.GetAsync(projectId, serverId, token);
        if (item is null) return NotFound();
        var result = ModelState.IsValid
            ? await integrations.HandleAsync(new(projectId, serverId, enabled, settings ?? ""), token)
            : ProjectMcpServerResult.Invalid;
        if (result == ProjectMcpServerResult.Saved)
        {
            TempData["ProjectMcpServerSaved"] = true;
            return RedirectToAction("Profile", "McpServers", new { id = serverId, projectId, tab = "configurations" });
        }
        ViewData["Error"] = result switch
        {
            ProjectMcpServerResult.Unavailable => "This integration is unavailable.",
            ProjectMcpServerResult.Conflict => "The configuration changed. Reload and try again.",
            _ => "Enter a JSON object with unique names and string values within the size limit."
        };
        var project = (await projects.HandleAsync(projectId, token))!;
        TempData["ProjectMcpServerCredentialNoticeError"] = true;
        TempData["ProjectMcpServerCredentialNotice"] = ViewData["Error"]?.ToString();
        return RedirectToAction("Profile", "McpServers", new { id = serverId, projectId, tab = "configurations" });
    }
    [HttpPost("{serverId:guid}/test")]
    public async Task<IActionResult> Test(Guid projectId, Guid serverId,
        [FromServices] Mediator.ISender sender, [FromServices] ILogger<ProjectMcpServersController> logger, CancellationToken token)
    {
        if (!await CanManageAsync(projectId, token)) return NotFound();
        bool success;
        string message;
        try
        {
            var count = await credentials.TestAsync(projectId, serverId, sender, token);
            success = true;
            message = $"{count} tools discovered.";
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Project MCP connection test failed: {ErrorType}", ex.GetType().Name);
            success = false;
            message = ex is UnauthorizedAccessException
                ? "The project credential is unavailable, expired or unauthorized."
                : "Check the integration endpoint, project credentials and connectivity, then try again.";
        }
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return Ok(new { success, message });
        TempData["ProjectMcpServerCredentialNoticeError"] = !success;
        TempData["ProjectMcpServerCredentialNotice"] = message;
        return RedirectToAction("Profile", "McpServers", new { id = serverId, projectId, tab = "configurations" });
    }

    [HttpPost("{serverId:guid}/credential")]
    public async Task<IActionResult> Credential(Guid projectId, Guid serverId, string? bearerToken,
        string? username, string? password, string? apiKeyHeader, string? apiKey,
        DateOnly? expirationDate, bool remove, CancellationToken token)
    {
        if (!await CanManageAsync(projectId, token)) return NotFound();
        var item = await integrations.GetAsync(projectId, serverId, token);
        if (item is null) return NotFound();
        var pending = new PendingMcpConnection("", "", item.AuthenticationType, bearerToken,
            expirationDate is { } date ? new DateTimeOffset(date.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero) : null)
        { Username = username, Password = password, ApiKeyHeader = apiKeyHeader, ApiKey = apiKey };
        var credential = pending.CreateCredential();
        var saved = ModelState.IsValid && (remove
            ? await credentials.RemoveAsync(projectId, serverId, token)
            : credential is not null && await credentials.SaveAsync(projectId, serverId, credential, pending.ExpiresAtUtc, token));
        TempData["ProjectMcpServerCredentialNoticeError"] = !saved;
        TempData["ProjectMcpServerCredentialNotice"] = saved ? (remove ? "Credential removed." : item.HasCredential ? "Credential updated." : "Credential saved.") :
            "Unable to update credentials. Save the project configuration first and check the authentication settings.";
        return RedirectToAction("Profile", "McpServers", new { id = serverId, projectId, tab = "configurations" });
    }

}
