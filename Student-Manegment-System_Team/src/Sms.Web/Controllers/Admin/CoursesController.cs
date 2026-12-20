using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sms.Web.Common;
using Sms.Web.Services.Admin;
using Sms.Web.ViewModels.Admin.Doctors;
using Sms.Web.ViewModels.Admin.Courses;

namespace Sms.Web.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/Courses")]
public sealed class CoursesController(
    ICourseService courseService,
    IDoctorService doctorService) : Controller
{
    private const string ViewsPath = "~/Views/Admin/Courses/";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        ViewData["Search"] = search;
        var result = await courseService.GetAllAsync(search, page, pageSize);
        if (!result.IsSuccess)
        {
            return BadRequest(result.Error);
        }

        return View($"{ViewsPath}Index.cshtml", result.Value);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var optionsError = await PopulateDoctorOptionsAsync(null);
        return optionsError ?? View($"{ViewsPath}Create.cshtml", new CourseCreateVm());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CourseCreateVm model)
    {
        if (!ModelState.IsValid)
        {
            var validationOptionsError = await PopulateDoctorOptionsAsync(model.DoctorId);
            return validationOptionsError ?? View($"{ViewsPath}Create.cshtml", model);
        }

        var result = await courseService.CreateAsync(model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? ValidationMessages.InvalidRequest);
            var serviceOptionsError = await PopulateDoctorOptionsAsync(model.DoctorId);
            return serviceOptionsError ?? View($"{ViewsPath}Create.cshtml", model);
        }

        return RedirectToAction(nameof(Details), new { id = result.Value!.CourseId });
    }

    [HttpGet("{id:int}/Details")]
    public async Task<IActionResult> Details(int id)
    {
        var result = await courseService.GetByIdAsync(id);
        return result.IsSuccess
            ? View($"{ViewsPath}Details.cshtml", result.Value)
            : NotFound();
    }

    [HttpGet("{id:int}/Edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await courseService.GetByIdAsync(id);
        if (!result.IsSuccess)
        {
            return NotFound();
        }

        var optionsError = await PopulateDoctorOptionsAsync(result.Value!.DoctorId);
        if (optionsError is not null)
        {
            return optionsError;
        }

        return View($"{ViewsPath}Edit.cshtml", new CourseEditVm
        {
            CourseId = result.Value.CourseId,
            Code = result.Value.Code,
            Title = result.Value.Title,
            CreditHours = result.Value.CreditHours,
            DoctorId = result.Value.DoctorId
        });
    }

    [HttpPost("{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CourseEditVm model)
    {
        if (!ModelState.IsValid)
        {
            var validationOptionsError = await PopulateDoctorOptionsAsync(model.DoctorId);
            return validationOptionsError ?? View($"{ViewsPath}Edit.cshtml", model);
        }

        var result = await courseService.UpdateAsync(id, model);
        if (result.IsSuccess)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        if (result.Error == ValidationMessages.NotFound)
        {
            return NotFound();
        }

        ModelState.AddModelError(string.Empty, result.Error ?? ValidationMessages.InvalidRequest);
        var serviceOptionsError = await PopulateDoctorOptionsAsync(model.DoctorId);
        return serviceOptionsError ?? View($"{ViewsPath}Edit.cshtml", model);
    }

    [HttpPost("{id:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await courseService.SoftDeleteAsync(id);
        if (!result.IsSuccess)
        {
            if (result.Error == ValidationMessages.NotFound)
            {
                return NotFound();
            }

            ModelState.AddModelError(string.Empty, result.Error ?? ValidationMessages.InvalidRequest);
            return BadRequest(result.Error);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult?> PopulateDoctorOptionsAsync(int? selectedDoctorId)
    {
        var result = await doctorService.GetAllForDropdownAsync();
        if (!result.IsSuccess)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, result.Error);
        }

        ViewData["DoctorOptions"] = new SelectList(
            result.Value!,
            nameof(DoctorDropdownItemVm.DoctorId),
            nameof(DoctorDropdownItemVm.FullName),
            selectedDoctorId);
        return null;
    }
}
