using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sms.Web.Common;
using Sms.Web.Services.Admin;
using Sms.Web.ViewModels.Admin.Students;

namespace Sms.Web.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/Students")]
public sealed class StudentsController(IStudentService studentService) : Controller
{
    private const string ViewsPath = "~/Views/Admin/Students/";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        ViewData["Search"] = search;
        var result = await studentService.GetAllAsync(search, page, pageSize);
        if (!result.IsSuccess)
        {
            return BadRequest(result.Error);
        }

        return View($"{ViewsPath}Index.cshtml", result.Value);
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View($"{ViewsPath}Create.cshtml", new StudentCreateVm());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentCreateVm model)
    {
        if (!ModelState.IsValid)
        {
            return View($"{ViewsPath}Create.cshtml", model);
        }

        var result = await studentService.CreateAsync(model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? ValidationMessages.InvalidRequest);
            return View($"{ViewsPath}Create.cshtml", model);
        }

        return RedirectToAction(nameof(Details), new { id = result.Value!.StudentId });
    }

    [HttpGet("{id:int}/Details")]
    public async Task<IActionResult> Details(int id)
    {
        var result = await studentService.GetByIdAsync(id);
        return result.IsSuccess
            ? View($"{ViewsPath}Details.cshtml", result.Value)
            : NotFound();
    }

    [HttpGet("{id:int}/Edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await studentService.GetByIdAsync(id);
        if (!result.IsSuccess)
        {
            return NotFound();
        }

        var student = result.Value!;
        return View($"{ViewsPath}Edit.cshtml", new StudentEditVm
        {
            StudentId = student.StudentId,
            FullName = student.FullName,
            Email = student.Email,
            Phone = student.Phone
        });
    }

    [HttpPost("{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentEditVm model)
    {
        if (!ModelState.IsValid)
        {
            return View($"{ViewsPath}Edit.cshtml", model);
        }

        var result = await studentService.UpdateAsync(id, model);
        if (result.IsSuccess)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        if (result.Error == ValidationMessages.NotFound)
        {
            return NotFound();
        }

        ModelState.AddModelError(string.Empty, result.Error ?? ValidationMessages.InvalidRequest);
        return View($"{ViewsPath}Edit.cshtml", model);
    }

    [HttpPost("{id:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await studentService.SoftDeleteAsync(id);
        if (!result.IsSuccess)
        {
            return result.Error == ValidationMessages.NotFound ? NotFound() : BadRequest(result.Error);
        }

        return RedirectToAction(nameof(Index));
    }
}
