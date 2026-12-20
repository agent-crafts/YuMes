using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.ProjectIntegrations;
using YuMes.Application.Projects.Queries;
using YuMes.Domain.Services;
using YuMes.Web.Authentication;
using YuMes.Web.ViewModels;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
[Route("projects/{projectId:guid}/integrations")]
[AutoValidateAntiforgeryToken]
public sealed class ProjectIntegrationsController(IApplicationContext application,
    CheckProjectAssignmentHandler assignment, GetProjectHandler projects, ProjectIntegrationHandler integrations) : Controller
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
        return View(new ProjectIntegrationListModel(project.Id, project.Name, await integrations.ListAsync(projectId, token)));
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
        return View(new ProjectIntegrationProfileModel(project.Id, project.Name, item, item.IsEnabled, formatted));
    }

    [HttpPost("{serverId:guid}")]
    public async Task<IActionResult> Save(Guid projectId, Guid serverId, bool enabled, string? settings, CancellationToken token)
    {
        if (!await CanManageAsync(projectId, token)) return NotFound();
        var item = await integrations.GetAsync(projectId, serverId, token);
        if (item is null) return NotFound();
        var result = ModelState.IsValid
            ? await integrations.HandleAsync(new(projectId, serverId, enabled, settings ?? ""), token)
            : ProjectIntegrationResult.Invalid;
        if (result == ProjectIntegrationResult.Saved)
        {
            TempData["ProjectIntegrationSaved"] = true;
            return RedirectToAction(nameof(Profile), new { projectId, serverId });
        }
        ViewData["Error"] = result switch
        {
            ProjectIntegrationResult.Unavailable => "This integration is unavailable or disabled globally.",
            ProjectIntegrationResult.Conflict => "The configuration changed. Reload and try again.",
            _ => "Enter a JSON object with unique names and string values within the size limit."
        };
        var project = (await projects.HandleAsync(projectId, token))!;
        return View("Profile", new ProjectIntegrationProfileModel(project.Id, project.Name, item, enabled, settings ?? ""));
    }
}
