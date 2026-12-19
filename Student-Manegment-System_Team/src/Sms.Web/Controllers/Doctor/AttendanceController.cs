using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sms.Web.Common;
using Sms.Web.Services.Doctors;
using Sms.Web.ViewModels.Doctor.Attendance;

namespace Sms.Web.Controllers.Doctor;

[Authorize(Roles = "Doctor")]
[Route("Doctor/Attendance")]
public sealed class AttendanceController(
    IAttendanceService attendanceService,
    IDoctorCourseService doctorCourseService) : Controller
{
    private const string ViewsPath = "~/Views/Doctor/Attendance/";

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
            return View($"{ViewsPath}Index.cshtml", new AttendancePageVm
            {
                Courses = assignedCourses.Items,
                Attendance = new PagedList<AttendanceListItemVm>()
            });
        }

        var attendance = await attendanceService.GetByCourseAsync(
            selectedCourseId.Value,
            search,
            page,
            pageSize);
        if (!attendance.IsSuccess)
        {
            if (attendance.Error == ValidationMessages.UnauthorizedOwnership)
            {
                return Forbid();
            }

            return attendance.Error == ValidationMessages.NotFound
                ? NotFound()
                : BadRequest(attendance.Error);
        }

        var enrollments = await attendanceService.GetEnrollmentOptionsAsync(selectedCourseId.Value);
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

        return View($"{ViewsPath}Index.cshtml", new AttendancePageVm
        {
            CourseId = selectedCourseId,
            Courses = assignedCourses.Items,
            Enrollments = enrollments.Value!,
            Attendance = attendance.Value!,
            NewAttendance = new AttendanceRecordVm
            {
                CourseId = selectedCourseId.Value,
                DateUtc = DateTime.UtcNow.Date,
                Status = Sms.Web.Models.Enums.AttendanceStatus.Present
            }
        });
    }

    [HttpPost("Record")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Record([Bind(Prefix = "NewAttendance")] AttendanceRecordVm model)
    {
        if (!ModelState.IsValid || model.DateUtc is null || model.Status is null)
        {
            TempData["ErrorMessage"] = FirstModelError() ?? ValidationMessages.InvalidRequest;
            return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
        }

        var result = await attendanceService.RecordAsync(
            model.CourseId,
            model.EnrollmentId,
            model.DateUtc.Value,
            model.Status.Value);
        if (!result.IsSuccess)
        {
            if (result.Error == ValidationMessages.UnauthorizedOwnership)
            {
                return Forbid();
            }

            TempData["ErrorMessage"] = result.Error ?? ValidationMessages.InvalidRequest;
            return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
        }

        TempData["StatusMessage"] = "Attendance recorded.";
        return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
    }

    [HttpPost("{attendanceId:int}/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int attendanceId, AttendanceUpdateVm model)
    {
        if (!ModelState.IsValid || model.Status is null)
        {
            TempData["ErrorMessage"] = FirstModelError() ?? ValidationMessages.InvalidRequest;
            return RedirectToAction(nameof(Index), new { courseId = model.CourseId });
        }

        var result = await attendanceService.UpdateAsync(attendanceId, model.Status.Value);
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

        TempData["StatusMessage"] = "Attendance updated.";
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
