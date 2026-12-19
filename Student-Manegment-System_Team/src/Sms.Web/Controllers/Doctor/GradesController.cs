using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sms.Web.Common;
using Sms.Web.Models.Enums;
using Sms.Web.Services.Doctors;
using Sms.Web.ViewModels.Doctor.Grades;

namespace Sms.Web.Controllers.Doctor;

[Authorize(Roles = "Doctor")]
[Route("Doctor/Grades")]
public sealed class GradesController(
    IGradeService gradeService,
    IDoctorCourseService doctorCourseService) : Controller
{
    private const string ViewsPath = "~/Views/Doctor/Grades/";

    [HttpGet("")]
    public async Task<IActionResult> Index(
        int? courseId,
        string? search,
        int page = 1,
        int pageSize = 10)
    {
        ViewData["Search"] = search;
        var assignedCourses = await doctorCourseService.GetAssignedCoursesAsync(1, 100);
        var selectedCourseId = courseId ?? assignedCourses.Items.FirstOrDefault()?.CourseId;
        if (selectedCourseId is null)
        {
            return View($"{ViewsPath}Index.cshtml", new GradePageVm
            {
                Courses = assignedCourses.Items,
                Grades = new PagedList<GradeListItemVm>()
            });
        }

        var grades = await gradeService.GetByCourseAsync(
            selectedCourseId.Value,
            search,
            page,
            pageSize);
        if (!grades.IsSuccess)
        {
            if (grades.Error == ValidationMessages.UnauthorizedOwnership)
            {
                return Forbid();
            }

            return grades.Error == ValidationMessages.NotFound
                ? NotFound()
                : BadRequest(grades.Error);
        }

        var enrollments = await gradeService.GetEnrollmentOptionsAsync(selectedCourseId.Value);
        if (!enrollments.IsSuccess)
        {
            if (enrollments.Error == ValidationMessages.UnauthorizedOwnership)
            {
                return Forbid();
            }

            return enrollments.Error == ValidationMessages.NotFound
                ? NotFound()
                : BadRequest(enrollments.Error);
        }

        return View($"{ViewsPath}Index.cshtml", new GradePageVm
        {
            CourseId = selectedCourseId,
            Courses = assignedCourses.Items,
            Enrollments = enrollments.Value!,
            Grades = grades.Value!,
            NewGrade = new GradeEnterVm
            {
                CourseId = selectedCourseId.Value,
                GradeType = GradeType.Midterm
            }
        });
    }

    [HttpPost("Enter")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enter([Bind(Prefix = "NewGrade")] GradeEnterVm model)
    {
        if (!ModelState.IsValid || model.GradeType is null || model.Score is null)
        {
            TempData["ErrorMessage"] = FirstModelError() ?? ValidationMessages.InvalidRequest;
            return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
        }

        var result = await gradeService.EnterAsync(
            model.CourseId,
            model.EnrollmentId,
            model.GradeType.Value,
            model.Score.Value);
        if (!result.IsSuccess)
        {
            if (result.Error == ValidationMessages.UnauthorizedOwnership)
            {
                return Forbid();
            }

            TempData["ErrorMessage"] = result.Error ?? ValidationMessages.InvalidRequest;
            return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
        }

        TempData["StatusMessage"] = "Grade entered.";
        return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
    }

    [HttpPost("{gradeId:int}/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int gradeId, GradeUpdateVm model)
    {
        if (!ModelState.IsValid || model.Score is null)
        {
            TempData["ErrorMessage"] = FirstModelError() ?? ValidationMessages.InvalidRequest;
            return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
        }

        var result = await gradeService.UpdateAsync(gradeId, model.Score.Value);
        if (!result.IsSuccess)
        {
            if (result.Error == ValidationMessages.UnauthorizedOwnership)
            {
                return Forbid();
            }

            if (result.Error == ValidationMessages.NotFound)
            {
                return NotFound();
            }

            TempData["ErrorMessage"] = result.Error ?? ValidationMessages.InvalidRequest;
            return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
        }

        TempData["StatusMessage"] = "Grade updated.";
        return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
    }

    private string? FirstModelError()
    {
        return ModelState.Values
            .SelectMany(value => value.Errors)
            .Select(error => error.ErrorMessage)
            .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));
    }
}
