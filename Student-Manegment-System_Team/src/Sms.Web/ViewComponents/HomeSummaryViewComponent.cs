using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sms.Web.Data;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Home;

namespace Sms.Web.ViewComponents;

/// <summary>
/// Supplies the signed-in home page with a summary of the data the current role owns.
/// Read-only: it never changes state, and it is only used by the home view.
/// </summary>
public sealed class HomeSummaryViewComponent(AppDbContext dbContext, ICurrentUserService currentUser)
    : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = new HomeSummaryVm();

        if (currentUser.IsInRole("Admin"))
        {
            await BuildAdminAsync(model);
        }
        else if (currentUser.IsInRole("Doctor"))
        {
            await BuildDoctorAsync(model);
        }
        else if (currentUser.IsInRole("Student"))
        {
            await BuildStudentAsync(model);
        }

        return View(model);
    }

    private async Task BuildAdminAsync(HomeSummaryVm model)
    {
        var studentCount = await dbContext.Students.CountAsync();
        var doctorCount = await dbContext.Doctors.CountAsync();
        var courseCount = await dbContext.Courses.CountAsync();
        var enrollmentCount = await dbContext.Enrollments.CountAsync();

        model.Role = "admin";
        model.Stats =
        [
            new HomeStatVm("Students", studentCount.ToString(), "On record", "admin"),
            new HomeStatVm("Doctors", doctorCount.ToString(), "Teaching staff", "doctor"),
            new HomeStatVm("Courses", courseCount.ToString(), "In the catalog", "admin"),
            new HomeStatVm("Enrollments", enrollmentCount.ToString(), "Student-course links", "student")
        ];

        model.ListTitle = "Newest students";
        model.ListHint = "The last few students added to the system.";
        model.ListController = "Students";
        model.ListAction = "Index";
        model.ListLinkText = "Open students";

        var students = await dbContext.Students
            .AsNoTracking()
            .OrderByDescending(student => student.StudentId)
            .Take(5)
            .Select(student => new { student.User.FullName, student.User.Email, student.Phone })
            .ToListAsync();

        model.Rows = students
            .Select(student => new HomeRowVm(student.FullName, student.Email + " · " + student.Phone, "Student"))
            .ToList();

        model.EmptyText = "No students have been added yet. Use Add student to create the first one.";
    }

    private async Task BuildDoctorAsync(HomeSummaryVm model)
    {
        var userId = currentUser.UserId;
        var doctorId = await dbContext.Doctors
            .Where(doctor => doctor.UserId == userId)
            .Select(doctor => (int?)doctor.DoctorId)
            .FirstOrDefaultAsync();

        model.Role = "doctor";

        if (doctorId is null)
        {
            model.Stats = [];
            model.ListTitle = "Recent attendance";
            model.ListHint = "Sessions you recorded recently.";
            model.EmptyText = "No doctor profile is linked to this account yet.";
            return;
        }

        var courseCount = await dbContext.Courses.CountAsync(course => course.DoctorId == doctorId);
        var studentCount = await dbContext.Enrollments
            .Where(enrollment => enrollment.Course.DoctorId == doctorId)
            .Select(enrollment => enrollment.StudentId)
            .Distinct()
            .CountAsync();
        var sessionCount = await dbContext.Attendances
            .CountAsync(attendance => attendance.Enrollment.Course.DoctorId == doctorId);
        var gradeCount = await dbContext.Grades
            .CountAsync(grade => grade.Enrollment.Course.DoctorId == doctorId);

        model.Stats =
        [
            new HomeStatVm("My courses", courseCount.ToString(), "Assigned to you", "doctor"),
            new HomeStatVm("Students", studentCount.ToString(), "Across your courses", "student"),
            new HomeStatVm("Sessions recorded", sessionCount.ToString(), "Attendance entries", "admin"),
            new HomeStatVm("Grades entered", gradeCount.ToString(), "Marks on record", "doctor")
        ];

        model.ListTitle = "Recent attendance";
        model.ListHint = "The last few sessions you recorded.";
        model.ListController = "Attendance";
        model.ListAction = "Index";
        model.ListLinkText = "Open attendance";

        var recent = await dbContext.Attendances
            .AsNoTracking()
            .Where(attendance => attendance.Enrollment.Course.DoctorId == doctorId)
            .OrderByDescending(attendance => attendance.DateUtc)
            .Take(5)
            .Select(attendance => new
            {
                Course = attendance.Enrollment.Course.Code,
                Student = attendance.Enrollment.Student.User.FullName,
                attendance.DateUtc,
                attendance.Status
            })
            .ToListAsync();

        model.Rows = recent
            .Select(row => new HomeRowVm(
                row.Course + " · " + row.Student,
                row.DateUtc.ToLocalTime().ToString("yyyy-MM-dd"),
                row.Status.ToString()))
            .ToList();

        model.EmptyText = "No attendance recorded yet. Open Attendance to record your first session.";
    }

    private async Task BuildStudentAsync(HomeSummaryVm model)
    {
        var userId = currentUser.UserId;
        var studentId = await dbContext.Students
            .Where(student => student.UserId == userId)
            .Select(student => (int?)student.StudentId)
            .FirstOrDefaultAsync();

        model.Role = "student";

        if (studentId is null)
        {
            model.Stats = [];
            model.ListTitle = "Latest grades";
            model.ListHint = "The newest marks on your record.";
            model.EmptyText = "No student profile is linked to this account yet.";
            return;
        }

        var courseCount = await dbContext.Enrollments.CountAsync(enrollment => enrollment.StudentId == studentId);
        var gradeQuery = dbContext.Grades.Where(grade => grade.Enrollment.StudentId == studentId);
        var gradeCount = await gradeQuery.CountAsync();
        var average = gradeCount == 0 ? (decimal?)null : await gradeQuery.AverageAsync(grade => grade.Score);
        var present = await dbContext.Attendances
            .CountAsync(attendance => attendance.Enrollment.StudentId == studentId
                && attendance.Status == Models.Enums.AttendanceStatus.Present);
        var absent = await dbContext.Attendances
            .CountAsync(attendance => attendance.Enrollment.StudentId == studentId
                && attendance.Status == Models.Enums.AttendanceStatus.Absent);

        model.Stats =
        [
            new HomeStatVm("My courses", courseCount.ToString(), "Enrolled this term", "student"),
            new HomeStatVm("Average score", average?.ToString("F2") ?? "-", "Out of 100", "student"),
            new HomeStatVm("Days present", present.ToString(), "Marked present", "doctor"),
            new HomeStatVm("Days absent", absent.ToString(), "Marked absent", "admin")
        ];

        model.ListTitle = "Latest grades";
        model.ListHint = "The newest marks your doctors entered.";
        model.ListController = "StudentPortal";
        model.ListAction = "Grades";
        model.ListLinkText = "Open my grades";

        var grades = await dbContext.Grades
            .AsNoTracking()
            .Where(grade => grade.Enrollment.StudentId == studentId)
            .OrderByDescending(grade => grade.GradeId)
            .Take(5)
            .Select(grade => new
            {
                Course = grade.Enrollment.Course.Code,
                grade.GradeType,
                grade.Score
            })
            .ToListAsync();

        model.Rows = grades
            .Select(grade => new HomeRowVm(grade.Course, grade.GradeType.ToString(), grade.Score.ToString("F2")))
            .ToList();

        model.EmptyText = "No grades yet. They appear here as soon as a doctor enters one.";
    }
}
