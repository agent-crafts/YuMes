using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Users.Queries;
using YuMes.Application.Users.Commands;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
[Route("settings/users")]
public sealed class UsersController(ListUsersHandler users) : Controller
{
    [HttpPost("{id:guid}/access")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAccess(Guid id, [FromForm] UserRole? role, [FromForm] bool? active,
        [FromServices] UpdateUserAccessHandler handler, CancellationToken token)
    {
        if (!ModelState.IsValid || role is null || active is null || !Enum.IsDefined(role.Value)) return BadRequest();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var owner) || owner == id) return Forbid();
        var invalidOwner = role == UserRole.Owner && !active.Value;
        var saved = !invalidOwner && await handler.HandleAsync(new(owner, id, role.Value, active.Value), token);
        TempData["AccessNotice"] = saved ? "Account access saved." : invalidOwner
            ? "Owners must be active. Select User or Project Manager to deactivate this account." : "The account could not be updated.";
        TempData["AccessNoticeError"] = !saved;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await users.HandleAsync("", UserSort.Account, false, 1, cancellationToken));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([FromForm] GridRequest request, CancellationToken cancellationToken)
    {
        var column = request.Sort switch { null or "account" => UserSort.Account, "email" => UserSort.Email, "role" => UserSort.Role, "status" => UserSort.Status, _ => (UserSort?)null };
        if (!ModelState.IsValid || request.Page < 1 || request.Search?.Length > 200 || column is null || request.Direction is not (null or "asc" or "desc")) return BadRequest();
        return View(await users.HandleAsync(request.Clear ? "" : request.Search ?? "", column.Value,
            request.Direction == "desc", request.Clear ? 1 : request.Page, cancellationToken));
    }
}