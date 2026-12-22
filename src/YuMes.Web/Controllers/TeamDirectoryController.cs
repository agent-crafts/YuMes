using Mediator;
using Microsoft.AspNetCore.Authorization;
using YuMes.Application.Agents.Queries;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.TeamDirectory.Commands;
using YuMes.Application.TeamDirectory.Queries;
using YuMes.Domain.Repositories;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.TeamDirectoryPolicy)]
[AutoValidateAntiforgeryToken]
public sealed class TeamDirectoryController(ListTeamDirectoryHandler directory, ISender sender) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromServices] IAuthorizationService authorization,
        CancellationToken token)
    {
        var canManage = (await authorization.AuthorizeAsync(User, YuMesAuthentication.TeamDirectoryPolicy)).Succeeded;
        var result = await directory.HandleAsync(token);
        return View(new TeamDirectoryPage(result, canManage));
    }

    [HttpGet]
    [Authorize(Policy = YuMesAuthentication.TeamDirectoryPolicy)]
    public async Task<IActionResult> MemberForm(Guid? id, CancellationToken token)
    {
        var result = await directory.HandleAsync(token);
        var form = new TeamMemberForm();
        if (id is Guid memberId)
        {
            var member = result.Members.SingleOrDefault(m => m.Id == memberId);
            if (member is null) return NotFound();
            form = new TeamMemberForm { Name = member.Name, Icon = member.Icon,
                AgentId = member.AgentId, DisciplineId = member.DisciplineId, ReportsToId = member.ReportsToId,
                Description = member.Description, AdditionalInstructions = await directory.GetAdditionalInstructionsAsync(memberId, token) };
        }
        var page = new TeamMemberEditPage(id, form, result, await sender.Send(new ListAgentsQuery(), token));
        return Request.Headers["X-YuMes-Member-Dialog"] == "1" ? PartialView("_MemberForm", page) : View(page);
    }

    [HttpGet]
    public async Task<IActionResult> Data(CancellationToken token) =>
        Json(await directory.HandleAsync(token));

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken token)
    {
        var result = await directory.HandleAsync(token);
        var member = result.Members.SingleOrDefault(m => m.Id == id);
        return member is null ? NotFound() : Json(member);
    }

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.TeamDirectoryPolicy)]
    public Task<IActionResult> Create([FromForm] TeamMemberForm form,
        [FromServices] CreateTeamMemberHandler handler, CancellationToken token) =>
        SaveAsync(null, form, () => handler.HandleAsync(new(form.Name, form.Icon,
            form.AgentId, form.DisciplineId, form.ReportsToId, form.Description, form.AdditionalInstructions), token), token);

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.TeamDirectoryPolicy)]
    public Task<IActionResult> Edit(Guid id, [FromForm] TeamMemberForm form,
        [FromServices] UpdateTeamMemberHandler handler, CancellationToken token) =>
        id == Guid.Empty ? Task.FromResult<IActionResult>(BadRequest()) :
            SaveAsync(id, form, () => handler.HandleAsync(new(id, form.Name, form.Icon,
                form.AgentId, form.DisciplineId, form.ReportsToId, form.Description, form.AdditionalInstructions), token), token);

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.TeamDirectoryPolicy)]
    public async Task<IActionResult> Delete(Guid id, [FromForm] string? confirmationName,
        [FromServices] DeleteTeamMemberHandler handler, CancellationToken token) =>
        id == Guid.Empty ? BadRequest() : Result(await handler.HandleAsync(new(id, confirmationName), token));

    private async Task<IActionResult> SaveAsync(Guid? id, TeamMemberForm form, Func<Task<TeamMemberSaveResult>> save, CancellationToken token)
    {
        if (form.AgentId == Guid.Empty) ModelState.AddModelError(nameof(form.AgentId), "Select an agent.");
        if (form.DisciplineId == Guid.Empty) ModelState.AddModelError(nameof(form.DisciplineId), "Select a discipline.");
        if (!ModelState.IsValid) return await InvalidMemberFormAsync(id, form, token);
        try
        {
            var result = await save();
            if (result == TeamMemberSaveResult.Saved) return Notice(id.HasValue ? "Team member updated successfully." : "Team member created successfully.", false);
            ModelState.AddModelError(string.Empty, MemberError(result));
        }
        catch (ArgumentException) { ModelState.AddModelError(string.Empty, "Invalid team member data."); }
        return await InvalidMemberFormAsync(id, form, token);
    }

    private async Task<IActionResult> InvalidMemberFormAsync(Guid? id, TeamMemberForm form, CancellationToken token)
    {
        var result = await directory.HandleAsync(token);
        ViewData["OpenMemberForm"] = new TeamMemberEditPage(id, form, result, await sender.Send(new ListAgentsQuery(), token));
        return View(nameof(Index), new TeamDirectoryPage(result, true));
    }

    private IActionResult DirectoryError(string message) => Notice(message, true);

    private IActionResult Notice(string message, bool error)
    {
        TempData["DirectoryNotice"] = message;
        TempData["DirectoryNoticeError"] = error;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Result(TeamMemberSaveResult result) =>
        result == TeamMemberSaveResult.Saved ? Notice("Team member deleted successfully.", false) : DirectoryError(MemberError(result));

    private static string MemberError(TeamMemberSaveResult result) => result switch
    {
        TeamMemberSaveResult.ConfirmationMismatch => "The name must match exactly.",
        TeamMemberSaveResult.NotFound => "Team member not found.",
        TeamMemberSaveResult.InvalidAgent => "Select an available agent.",
        TeamMemberSaveResult.InvalidDiscipline => "Select an active discipline.",
        TeamMemberSaveResult.InvalidReportingLine => "Select a valid reporting member.",
        TeamMemberSaveResult.HasReports => "Reassign reporting members before deleting this member.",
        _ => "The team directory changed. Reload and try again."
    };
}
