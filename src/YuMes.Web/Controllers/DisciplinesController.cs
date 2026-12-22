using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Disciplines.Commands;
using YuMes.Application.Disciplines.Queries;
using YuMes.Domain.Repositories;
using YuMes.Web.Authentication;
using YuMes.Web.ViewModels.Disciplines;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
[AutoValidateAntiforgeryToken]
public sealed class DisciplinesController(ISender sender) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token) =>
        View(await sender.Send(new ListDisciplinesQuery(), token));

    [HttpGet]
    public async Task<IActionResult> Profile(Guid id, CancellationToken token)
    {
        var discipline = await sender.Send(new GetDisciplineProfileQuery(id), token);
        return discipline is null ? NotFound() : View(discipline);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] DisciplineForm form, CancellationToken token)
    {
        if (!ModelState.IsValid)
            return Notice("Enter a valid discipline name and a description of at most 1000 characters.", true);

        try
        {
            var result = await sender.Send(new CreateDisciplineCommand(form.Name, form.Description), token);
            return result == DisciplineSaveResult.Saved
                ? Notice("Discipline created successfully.", false)
                : Notice(DisciplineError(result), true);
        }
        catch (ArgumentException)
        {
            return Notice("Invalid discipline name or description.", true);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, [FromForm] DisciplineForm form, CancellationToken token)
    {
        if (id == Guid.Empty) return BadRequest();
        if (ModelState.IsValid)
        {
            try
            {
                var result = await sender.Send(new UpdateDisciplineCommand(id, form.Name, form.Description), token);
                if (result == DisciplineSaveResult.Saved)
                    return Notice("Discipline updated successfully.", false, id);
                if (result == DisciplineSaveResult.NotFound) return NotFound();
                ModelState.AddModelError(string.Empty, DisciplineError(result));
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(string.Empty, "Invalid discipline name or description.");
            }
        }

        var discipline = await sender.Send(new GetDisciplineProfileQuery(id), token);
        if (discipline is null) return NotFound();
        ViewData["DisciplineForm"] = form;
        return View(nameof(Profile), discipline);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, [FromForm] string? confirmationName, CancellationToken token)
    {
        if (id == Guid.Empty) return BadRequest();
        var result = await sender.Send(new DeleteDisciplineCommand(id, confirmationName), token);
        return result switch
        {
            DisciplineSaveResult.Saved => Notice("Discipline deleted successfully.", false),
            DisciplineSaveResult.NotFound => NotFound(),
            _ => Notice(DisciplineError(result), true, id)
        };
    }

    private static string DisciplineError(DisciplineSaveResult result) => result switch
    {
        DisciplineSaveResult.ConfirmationMismatch => "The name must match exactly.",
        DisciplineSaveResult.NotFound => "Discipline not found.",
        DisciplineSaveResult.HasMembers => "Reassign active agents and team members before deleting this discipline.",
        _ => "The discipline changed. Reload and try again."
    };

    private IActionResult Notice(string message, bool error, Guid? disciplineId = null)
    {
        TempData["DisciplineNotice"] = message;
        TempData["DisciplineNoticeError"] = error;
        return disciplineId.HasValue
            ? RedirectToAction(nameof(Profile), new { id = disciplineId.Value })
            : RedirectToAction(nameof(Index));
    }
}
