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
        var item = await integrations.GetAsync(projectId, serverId, token);
        if (item is null) return NotFound();
        var project = (await projects.HandleAsync(projectId, token))!;
        using var json = JsonDocument.Parse(item.Settings);
        var formatted = JsonSerializer.Serialize(json.RootElement, new JsonSerializerOptions { WriteIndented = true });
        return View(new ProjectMcpServerProfileModel(project.Id, project.Name, item, item.IsEnabled, formatted));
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
            return RedirectToAction(nameof(Profile), new { projectId, serverId, tab = "configurations" });
        }
        ViewData["Error"] = result switch
        {
            ProjectMcpServerResult.Unavailable => "This integration is unavailable.",
            ProjectMcpServerResult.Conflict => "The configuration changed. Reload and try again.",
            _ => "Enter a JSON object with unique names and string values within the size limit."
        };
        var project = (await projects.HandleAsync(projectId, token))!;
        return View("Profile", new ProjectMcpServerProfileModel(project.Id, project.Name, item, enabled, settings ?? ""));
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
        TempData["ProjectMcpServerCredentialNotice"] = saved ? "Credential updated." :
            "Unable to update credentials. Save the project configuration first and check the authentication settings.";
        return RedirectToAction(nameof(Profile), new { projectId, serverId, tab = "configurations" });
    }

}
