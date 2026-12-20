using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Departments.Commands;
using YuMes.Application.Departments.Queries;
using YuMes.Domain.Repositories;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
[AutoValidateAntiforgeryToken]
public sealed class DepartmentsController(ListDepartmentsHandler departments) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token) =>
        View(await departments.HandleAsync(token));

    [HttpPost]
    public Task<IActionResult> Create([FromForm] DepartmentForm form,
        [FromServices] CreateDepartmentHandler handler, CancellationToken token) =>
        SaveDepartmentAsync(() => handler.HandleAsync(new(form.Name, form.Description), token), "Department created successfully.");

    [HttpPost]
    public Task<IActionResult> Edit(Guid id, [FromForm] DepartmentForm form,
        [FromServices] UpdateDepartmentHandler handler, CancellationToken token) =>
        id == Guid.Empty ? Task.FromResult<IActionResult>(BadRequest()) : SaveDepartmentAsync(() => handler.HandleAsync(new(id, form.Name, form.Description), token), "Department updated successfully.");

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, [FromForm] string? confirmationName,
        [FromServices] DeleteDepartmentHandler handler, CancellationToken token) =>
        id == Guid.Empty ? BadRequest() : DepartmentResult(await handler.HandleAsync(new(id, confirmationName), token), "Department deleted successfully.");

    private async Task<IActionResult> SaveDepartmentAsync(Func<Task<DepartmentSaveResult>> save, string success)
    {
        if (!ModelState.IsValid) return DirectoryError("Enter a valid department name and a description of at most 1000 characters.");
        try { return DepartmentResult(await save(), success); }
        catch (ArgumentException) { return DirectoryError("Invalid department name or description."); }
    }

    private IActionResult DepartmentResult(DepartmentSaveResult result, string success) => result switch
    {
        DepartmentSaveResult.Saved => Notice(success, false),
        DepartmentSaveResult.ConfirmationMismatch => DirectoryError("The name must match exactly."),
        DepartmentSaveResult.NotFound => DirectoryError("Department not found."),
        DepartmentSaveResult.HasMembers => DirectoryError("Reassign active members before deleting this department."),
        _ => DirectoryError("The department changed. Reload and try again.")
    };

    private IActionResult DirectoryError(string message) => Notice(message, true);

    private IActionResult Notice(string message, bool error)
    {
        TempData["DepartmentNotice"] = message;
        TempData["DepartmentNoticeError"] = error;
        return RedirectToAction(nameof(Index));
    }
}
