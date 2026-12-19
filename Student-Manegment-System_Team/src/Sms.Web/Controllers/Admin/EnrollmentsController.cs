using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sms.Web.Common;
using Sms.Web.Services.Admin;
using Sms.Web.ViewModels.Admin.Courses;
using Sms.Web.ViewModels.Admin.Enrollments;
using Sms.Web.ViewModels.Admin.Students;

namespace Sms.Web.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/Enrollments")]
public sealed class EnrollmentsController(
    IEnrollmentService enrollmentService,
    IStudentService studentService,
    ICourseService courseService) : Controller
{
    private const string ViewsPath = "~/Views/Admin/Enrollments/";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        ViewData["Search"] = search;
        var result = await enrollmentService.GetAllAsync(search, page, pageSize);
        if (!result.IsSuccess)
        {
            return BadRequest(result.Error);
        }

        return View($"{ViewsPath}Index.cshtml", result.Value);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var optionsError = await PopulateDropdownsAsync(null, null);
        return optionsError ?? View($"{ViewsPath}Create.cshtml", new EnrollmentCreateVm());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EnrollmentCreateVm model)
    {
        if (!ModelState.IsValid)
        {
            var validationOptionsError = await PopulateDropdownsAsync(model.StudentId, model.CourseId);
            return validationOptionsError ?? View($"{ViewsPath}Create.cshtml", model);
        }

        var result = await enrollmentService.CreateAsync(model.StudentId, model.CourseId);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? ValidationMessages.InvalidRequest);
            var serviceOptionsError = await PopulateDropdownsAsync(model.StudentId, model.CourseId);
            return serviceOptionsError ?? View($"{ViewsPath}Create.cshtml", model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/Remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var result = await enrollmentService.RemoveAsync(id);
        if (!result.IsSuccess)
        {
            if (result.Error == ValidationMessages.NotFound)
            {
                return NotFound();
            }

            TempData["ErrorMessage"] = result.Error ?? ValidationMessages.InvalidRequest;
            return RedirectToAction(nameof(Index));
        }

        TempData["StatusMessage"] = "Enrollment removed.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult?> PopulateDropdownsAsync(int? selectedStudentId, int? selectedCourseId)
    {
        var students = await studentService.GetAllForDropdownAsync();
        if (!students.IsSuccess)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, students.Error);
        }

        var courses = await courseService.GetAllForDropdownAsync();
        if (!courses.IsSuccess)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, courses.Error);
        }

        ViewData["StudentOptions"] = new SelectList(
            students.Value!,
            nameof(StudentDropdownItemVm.StudentId),
            nameof(StudentDropdownItemVm.FullName),
            selectedStudentId);
        ViewData["CourseOptions"] = new SelectList(
            courses.Value!,
            nameof(CourseDropdownItemVm.CourseId),
            nameof(CourseDropdownItemVm.DisplayName),
            selectedCourseId);
        return null;
    }
}
