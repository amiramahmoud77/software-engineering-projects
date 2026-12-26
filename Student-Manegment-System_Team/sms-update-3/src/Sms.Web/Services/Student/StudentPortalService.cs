using Microsoft.EntityFrameworkCore;
using Sms.Web.Common;
using Sms.Web.Data;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Student.Portal;

namespace Sms.Web.Services.Students;

public sealed class StudentPortalService(
    AppDbContext dbContext,
    ICurrentUserService currentUserService) : IStudentPortalService
{
    public async Task<Result<StudentPortalVm>> GetPortalAsync()
    {
        var userId = currentUserService.UserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<StudentPortalVm>.Failure(ValidationMessages.UnauthorizedOwnership);
        }

        var student = await dbContext.Students
            .AsNoTracking()
            .Include(entity => entity.User)
            .FirstOrDefaultAsync(entity => entity.UserId == userId);

        if (student is null)
        {
            return Result<StudentPortalVm>.Failure(ValidationMessages.NotFound);
        }

        var enrollments = await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == student.StudentId)
            .Include(enrollment => enrollment.Course)
                .ThenInclude(course => course.Doctor)
                    .ThenInclude(doctor => doctor.User)
            .Include(enrollment => enrollment.Grades)
            .Include(enrollment => enrollment.Attendances)
            .OrderBy(enrollment => enrollment.Course.Code)
            .ToListAsync();

        var courses = enrollments
            .Select(enrollment => new StudentCourseVm
            {
                CourseId = enrollment.CourseId,
                Code = enrollment.Course.Code,
                Title = enrollment.Course.Title,
                CreditHours = enrollment.Course.CreditHours,
                DoctorName = enrollment.Course.Doctor.User.FullName,
                EnrolledOnUtc = enrollment.EnrollDateUtc
            })
            .ToList();

        var grades = enrollments
            .SelectMany(enrollment => enrollment.Grades.Select(grade => new StudentGradeVm
            {
                CourseCode = enrollment.Course.Code,
                CourseTitle = enrollment.Course.Title,
                GradeType = grade.GradeType,
                Score = grade.Score
            }))
            .OrderBy(grade => grade.CourseCode)
            .ThenBy(grade => grade.GradeType)
            .ToList();

        var attendance = enrollments
            .SelectMany(enrollment => enrollment.Attendances.Select(record => new StudentAttendanceVm
            {
                CourseCode = enrollment.Course.Code,
                CourseTitle = enrollment.Course.Title,
                DateUtc = record.DateUtc,
                Status = record.Status
            }))
            .OrderByDescending(record => record.DateUtc)
            .ThenBy(record => record.CourseCode)
            .ToList();

        return Result<StudentPortalVm>.Success(new StudentPortalVm
        {
            FullName = student.User.FullName,
            Email = student.User.Email ?? string.Empty,
            Phone = student.Phone,
            Courses = courses,
            Grades = grades,
            Attendance = attendance
        });
    }
}
