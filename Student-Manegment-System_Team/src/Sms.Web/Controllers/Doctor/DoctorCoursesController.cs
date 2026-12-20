using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sms.Web.Common;
using Sms.Web.Services.Doctors;
using Sms.Web.ViewModels.Doctor.Courses;

namespace Sms.Web.Controllers.Doctor;

[Authorize(Roles = "Doctor")]
[Route("Doctor/DoctorCourses")]
public sealed class DoctorCoursesController(IDoctorCourseService doctorCourseService) : Controller
{
    private const string ViewsPath = "~/Views/Doctor/DoctorCourses/";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        ViewData["Search"] = search;
        var result = await doctorCourseService.GetAssignedCoursesAsync(search, page, pageSize);
        return View($"{ViewsPath}Index.cshtml", result);
    }

    [HttpGet("{courseId:int}/Students")]
    public async Task<IActionResult> Students(int courseId, int page = 1, int pageSize = 10)
    {
        var result = await doctorCourseService.GetCourseStudentsAsync(courseId, page, pageSize);
        if (!result.IsSuccess)
        {
            if (result.Error == ValidationMessages.UnauthorizedOwnership)
            {
                return Forbid();
            }

            return result.Error == ValidationMessages.NotFound
                ? NotFound()
                : BadRequest(result.Error);
        }

        return View($"{ViewsPath}Students.cshtml", new CourseStudentsVm
        {
            CourseId = courseId,
            Students = result.Value!
        });
    }
}
