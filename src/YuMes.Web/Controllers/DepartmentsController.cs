using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Departments.Commands;
using YuMes.Application.Departments.Queries;
using YuMes.Domain.Repositories;
using YuMes.Web.Authentication;
using YuMes.Web.ViewModels.Departments;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
[AutoValidateAntiforgeryToken]
public sealed class DepartmentsController(ISender sender) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token) =>
        View(await sender.Send(new ListDepartmentsQuery(), token));

    [HttpGet]
    public async Task<IActionResult> Profile(Guid id, CancellationToken token)
    {
        var department = await sender.Send(new GetDepartmentProfileQuery(id), token);
        return department is null ? NotFound() : View(department);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] DepartmentForm form, CancellationToken token)
    {
        if (!ModelState.IsValid)
            return Notice("Enter a valid department name and a description of at most 1000 characters.", true);

        try
        {
            var result = await sender.Send(new CreateDepartmentCommand(form.Name, form.Description), token);
            return result == DepartmentSaveResult.Saved
                ? Notice("Department created successfully.", false)
                : Notice(DepartmentError(result), true);
        }
        catch (ArgumentException)
        {
            return Notice("Invalid department name or description.", true);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, [FromForm] DepartmentForm form, CancellationToken token)
    {
        if (id == Guid.Empty) return BadRequest();
        if (ModelState.IsValid)
        {
            try
            {
                var result = await sender.Send(new UpdateDepartmentCommand(id, form.Name, form.Description), token);
                if (result == DepartmentSaveResult.Saved)
                    return Notice("Department updated successfully.", false, id);
                if (result == DepartmentSaveResult.NotFound) return NotFound();
                ModelState.AddModelError(string.Empty, DepartmentError(result));
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(string.Empty, "Invalid department name or description.");
            }
        }

        var department = await sender.Send(new GetDepartmentProfileQuery(id), token);
        if (department is null) return NotFound();
        ViewData["DepartmentForm"] = form;
        return View(nameof(Profile), department);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, [FromForm] string? confirmationName, CancellationToken token)
    {
        if (id == Guid.Empty) return BadRequest();
        var result = await sender.Send(new DeleteDepartmentCommand(id, confirmationName), token);
        return result switch
        {
            DepartmentSaveResult.Saved => Notice("Department deleted successfully.", false),
            DepartmentSaveResult.NotFound => NotFound(),
            _ => Notice(DepartmentError(result), true, id)
        };
    }

    private static string DepartmentError(DepartmentSaveResult result) => result switch
    {
        DepartmentSaveResult.ConfirmationMismatch => "The name must match exactly.",
        DepartmentSaveResult.NotFound => "Department not found.",
        DepartmentSaveResult.HasMembers => "Reassign active agents and team members before deleting this department.",
        _ => "The department changed. Reload and try again."
    };

    private IActionResult Notice(string message, bool error, Guid? departmentId = null)
    {
        TempData["DepartmentNotice"] = message;
        TempData["DepartmentNoticeError"] = error;
        return departmentId.HasValue
            ? RedirectToAction(nameof(Profile), new { id = departmentId.Value })
            : RedirectToAction(nameof(Index));
    }
}
