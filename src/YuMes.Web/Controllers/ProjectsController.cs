using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Projects.Commands;
using Mediator;
using YuMes.Application.ProjectAgents.Queries;
using YuMes.Application.ProjectMcpServers.Queries;
using YuMes.Application.Projects.Queries;
using YuMes.Application.Users.Queries;
using YuMes.Domain.Repositories;
using YuMes.Domain.Enums;
using YuMes.Domain.Services;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class ProjectsController(
    IApplicationContext application,
    CheckProjectManagementHandler assignment) : Controller
{
    [HttpGet]
    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    public async Task<IActionResult> Index([FromServices] ISender sender, CancellationToken token)
    {
        var projects = HttpContext.Items[ProjectContextMiddleware.ProjectsKey] as IReadOnlyList<ProjectSummary> ?? [];
        var badges = new Dictionary<Guid, (int Agents, int Integrations, string Models)>();
        foreach (var project in projects)
        {
            var agents = await sender.Send(new ListProjectAgentsQuery(project.Id, true), token);
            var integrations = await sender.Send(new ListProjectMcpServersQuery(project.Id, true), token);

            if (agents is null || integrations is null)
            {
                continue;
            }

            var enabledAgents = agents.Where(a => a.Status == AgentStatus.Active).ToArray();
            var models = enabledAgents.Select(a => a.ActiveModel).OfType<string>()
                .Where(m => !string.IsNullOrWhiteSpace(m)).Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(m => m, StringComparer.OrdinalIgnoreCase);
            badges[project.Id] = (enabledAgents.Length, integrations.Items.Count(i => i.IsEnabled), string.Join(", ", models));
        }

        ViewData["ProjectCardBadges"] = badges;
        return View(projects);
    }

    [HttpGet]
    public IActionResult Current() => HttpContext.Items[ProjectContextMiddleware.SelectedKey] is Guid id
        ? RedirectToAction(nameof(Profile), new { id }) : Forbid();

    private Task<bool> CanManageAsync(Guid id, CancellationToken token) =>
        User.IsInRole("Owner") ? Task.FromResult(true) :
        application.UserId is Guid userId ? assignment.HandleAsync(id, userId, token) : Task.FromResult(false);

    [HttpGet]
    public async Task<IActionResult> Profile(Guid id, [FromServices] GetProjectHandler project,
        [FromServices] ListProjectMembersHandler members, [FromServices] ListUsersHandler users,
        [FromServices] ISender sender, CancellationToken token, string search = "", int page = 1, bool assignMembers = false)
    {
        if (id == Guid.Empty || page < 1)
        {
            return BadRequest();
        }

        var canManage = await CanManageAsync(id, token);

        if (!canManage && (HttpContext.Items[ProjectContextMiddleware.ProjectsKey] is not IReadOnlyList<ProjectSummary> accessible || !accessible.Any(p => p.Id == id)))
        {
            return NotFound();
        }

        ViewData["CanManageProject"] = canManage;
        assignMembers = assignMembers && canManage;
        var item = await project.HandleAsync(id, token);

        if (item is null)
        {
            return NotFound();
        }

        var assigned = canManage ? await members.HandleAsync(id, token) : Array.Empty<ProjectMemberSummary>();
        var candidates = canManage
            ? await users.HandleAsync(search.Trim(), UserSort.Account, false, page, token, unassignedToProjectId: id)
            : null;
        ViewData["OpenAssignMembers"] = assignMembers;

        if (!canManage)
        {
            return View(new ProjectProfileViewModel(item, assigned, null, []));
        }

        var integrations = await sender.Send(new ListProjectMcpServersQuery(id, User.IsInRole("Owner")), token);

        if (integrations is null)
        {
            return NotFound();
        }

        var agents = await sender.Send(new ListProjectAgentsQuery(id, User.IsInRole("Owner")), token);

        if (agents is null)
        {
            return NotFound();
        }

        ViewData["ProjectAgents"] = agents.Where(agent => agent.Status == AgentStatus.Active).ToArray();
        return View(new ProjectProfileViewModel(item, assigned, candidates, integrations.Items.Where(integration => integration.IsEnabled).ToArray()));
    }

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    public Task<IActionResult> Create(
        [FromForm] ProjectForm form,
        [FromServices] CreateProjectHandler handler,
        CancellationToken token) =>
        SaveAsync(form, () => handler.HandleAsync(new(form.Name, form.Description, form.LogoUrl), token), "Project created successfully.");

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
    public async Task<IActionResult> Edit(
        Guid id,
        [FromForm] ProjectForm form,
        [FromServices] UpdateProjectHandler handler,
        CancellationToken token)
    {
        if (id == Guid.Empty)
        {
            return BadRequest();
        }

        if (!await CanManageAsync(id, token))
        {
            return NotFound();
        }

        return await EditProfileAsync(id, form, handler, token);
    }

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromForm] string? confirmationName,
        [FromServices] DeleteProjectHandler handler,
        CancellationToken token) =>
        id == Guid.Empty ? BadRequest() : Notice(await handler.HandleAsync(new(id, confirmationName), token), "Project deleted successfully.");

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
    public async Task<IActionResult> Assign(
        Guid id,
        Guid userId,
        [FromServices] AssignProjectMemberHandler handler,
        CancellationToken token,
        string search = "",
        int page = 1,
        UserRole role = UserRole.User)
    {
        if (!ModelState.IsValid || id == Guid.Empty || userId == Guid.Empty || page < 1)
        {
            return BadRequest();
        }

        if (!await CanManageAsync(id, token))
        {
            return NotFound();
        }

        if (role == UserRole.ProjectManager && !User.IsInRole("Owner"))
        {
            return Forbid();
        }

        var result = await handler.HandleAsync(new(id, userId, role), token);
        var response = Notice(result, "Member assigned.", id, "members");
        return result is ProjectSaveResult.Saved or ProjectSaveResult.NotFound ? response :
            RedirectToAction(nameof(Profile), new { id, search, page, assignMembers = true, tab = "members" });
    }

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
    public async Task<IActionResult> AssignMembers(
        Guid id,
        [FromForm] Guid[] userIds,
        [FromForm] UserRole[] roles,
        [FromServices] AssignProjectMemberHandler handler,
        CancellationToken token)
    {
        if (!ModelState.IsValid || id == Guid.Empty || userIds is null || roles is null ||
            userIds.Length == 0 || userIds.Length != roles.Length ||
            userIds.Any(userId => userId == Guid.Empty) || userIds.Distinct().Count() != userIds.Length ||
            roles.Any(role => role != UserRole.User && role != UserRole.ProjectManager) ||
            roles.Count(role => role == UserRole.ProjectManager) > 1)
        {
            return BadRequest();
        }

        if (!await CanManageAsync(id, token))
        {
            return NotFound();
        }

        if (roles.Contains(UserRole.ProjectManager) && !User.IsInRole("Owner"))
        {
            return Forbid();
        }

        var assignments = userIds.Zip(roles, (userId, role) => (UserId: userId, Role: role))
            .OrderBy(item => item.Role == UserRole.ProjectManager).ToArray();
        var saved = 0;
        foreach (var item in assignments)
        {
            var result = await handler.HandleAsync(new(id, item.UserId, item.Role), token);

            if (result == ProjectSaveResult.Saved)
            {
                saved++;
            }
        }

        return Message(saved == assignments.Length ? "Members assigned." : $"{saved} of {assignments.Length} members assigned. Reload and retry the remaining accounts.", saved != assignments.Length, id, "members");
    }

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    public async Task<IActionResult> ChangeRole(Guid id, Guid userId, UserRole role,
        [FromServices] AssignProjectMemberHandler handler, CancellationToken token)
    {
        if (!ModelState.IsValid || id == Guid.Empty || userId == Guid.Empty)
        {
            return BadRequest();
        }

        return Notice(await handler.HandleAsync(new(id, userId, role, true), token), "Project role updated.", id, "members");
    }

    [HttpPost]
    [Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
    public async Task<IActionResult> Remove(
        Guid id,
        Guid userId,
        [FromForm] string? confirmationName,
        [FromServices] RemoveProjectMemberHandler handler,
        CancellationToken token)
    {
        if (id == Guid.Empty || userId == Guid.Empty)
        {
            return BadRequest();
        }

        if (!await CanManageAsync(id, token))
        {
            return NotFound();
        }

        return Notice(await handler.HandleAsync(new(id, userId, confirmationName), token), "Member removed.", id, "members");
    }

    private async Task<IActionResult> EditProfileAsync(
        Guid id,
        ProjectForm form,
        UpdateProjectHandler handler,
        CancellationToken token)
    {
        await SaveAsync(form, () => handler.HandleAsync(new(id, form.Name, form.Description, form.LogoUrl), token), "Project updated successfully.");
        return RedirectToAction(nameof(Profile), new { id });
    }

    private async Task<IActionResult> SaveAsync(
        ProjectForm form,
        Func<Task<ProjectSaveResult>> save,
        string success)
    {
        if (!ModelState.IsValid || !ProjectForm.IsSafeLogo(form.LogoUrl))
        {
            return Message("Enter valid project details and an HTTPS logo URL.", true);
        }
        try
        {
            return Notice(await save(), success);
        }
        catch (ArgumentException) { return Message("Invalid project details.", true); }
    }

    private IActionResult Notice(
        ProjectSaveResult result,
        string success,
        Guid? id = null,
        string? tab = null) =>
        Message(result switch
        {
            ProjectSaveResult.Saved => success,
            ProjectSaveResult.ConfirmationMismatch => "The name must match exactly.",
        ProjectSaveResult.NotFound => "Project not found.",
            ProjectSaveResult.UserNotFound => "User not found.",
            ProjectSaveResult.InactiveUser => "Inactive users cannot be assigned.",
            ProjectSaveResult.AlreadyAssigned => "User is already assigned.",
            ProjectSaveResult.InvalidRole => "Select User or Project Manager.",
            ProjectSaveResult.ManagerRequired => "Assign another project manager before removing or changing this one.",
            ProjectSaveResult.NotAssigned => "User is not assigned.",
            ProjectSaveResult.DuplicateName => "Project name already exists.",
            _ => "The project changed. Reload and try again."
        }, result != ProjectSaveResult.Saved, result == ProjectSaveResult.NotFound ? null : id, tab);

    private IActionResult Message(string message, bool error, Guid? id = null, string? tab = null)
    {
        TempData["ProjectNotice"] = message;
        TempData["ProjectNoticeError"] = error;
        return id.HasValue ? RedirectToAction(nameof(Profile), new { id, tab }) : RedirectToAction(User.IsInRole("Owner") ? nameof(Index) : nameof(Current));
    }
}
