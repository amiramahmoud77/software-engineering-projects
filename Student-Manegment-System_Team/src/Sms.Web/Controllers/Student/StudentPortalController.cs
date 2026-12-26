using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sms.Web.Common;
using Sms.Web.Services.Students;

namespace Sms.Web.Controllers.Student;

[Authorize(Roles = "Student")]
[Route("Student")]
public sealed class StudentPortalController(IStudentPortalService studentPortalService) : Controller
{
    private const string ViewsPath = "~/Views/Student/StudentPortal/";

    [HttpGet("")]
    public IActionResult Index()
    {
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpGet("Dashboard")]
    public Task<IActionResult> Dashboard()
    {
        return RenderAsync("Dashboard.cshtml");
    }

    [HttpGet("Courses")]
    public Task<IActionResult> Courses()
    {
        return RenderAsync("Courses.cshtml");
    }

    [HttpGet("Grades")]
    public Task<IActionResult> Grades()
    {
        return RenderAsync("Grades.cshtml");
    }

    [HttpGet("Attendance")]
    public Task<IActionResult> Attendance()
    {
        return RenderAsync("Attendance.cshtml");
    }

    private async Task<IActionResult> RenderAsync(string viewName)
    {
        var result = await studentPortalService.GetPortalAsync();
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

        return View($"{ViewsPath}{viewName}", result.Value!);
    }
}
