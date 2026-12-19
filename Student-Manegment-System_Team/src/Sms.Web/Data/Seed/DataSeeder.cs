using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Models.Enums;

namespace Sms.Web.Data.Seed;

public sealed class DataSeeder(
    UserManager<ApplicationUser> userManager,
    AppDbContext dbContext)
{
    public async Task SeedAsync()
    {
        var doctorUser = await userManager.FindByEmailAsync("doctor@sms.local")
            ?? throw new InvalidOperationException("The seeded Doctor account does not exist.");
        var studentUser = await userManager.FindByEmailAsync("student@sms.local")
            ?? throw new InvalidOperationException("The seeded Student account does not exist.");

        var doctorId = await dbContext.Doctors.IgnoreQueryFilters().AsNoTracking()
            .Where(doctor => doctor.UserId == doctorUser.Id)
            .Select(doctor => doctor.DoctorId)
            .SingleOrDefaultAsync();
        var studentId = await dbContext.Students.IgnoreQueryFilters().AsNoTracking()
            .Where(student => student.UserId == studentUser.Id)
            .Select(student => student.StudentId)
            .SingleOrDefaultAsync();
        if (doctorId == 0 || studentId == 0)
        {
            throw new InvalidOperationException("The seeded Doctor and Student profiles must exist.");
        }

        var programmingCourseId = await EnsureCourseAsync(
            doctorId,
            "CS101",
            "Introduction to Programming");
        await EnsureCourseAsync(doctorId, "CS102", "Data Structures");

        var enrollmentId = await dbContext.Enrollments.IgnoreQueryFilters().AsNoTracking()
            .Where(enrollment =>
                enrollment.StudentId == studentId &&
                enrollment.CourseId == programmingCourseId)
            .Select(enrollment => enrollment.EnrollmentId)
            .SingleOrDefaultAsync();
        if (enrollmentId == 0)
        {
            var enrollment = new Enrollment
            {
                StudentId = studentId,
                CourseId = programmingCourseId,
                EnrollDateUtc = DateTime.UtcNow
            };
            dbContext.Enrollments.Add(enrollment);
            await dbContext.SaveChangesAsync();
            enrollmentId = enrollment.EnrollmentId;
        }

        if (!await dbContext.Attendances.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(attendance => attendance.EnrollmentId == enrollmentId))
        {
            dbContext.Attendances.Add(new Attendance
            {
                EnrollmentId = enrollmentId,
                DateUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc),
                Status = AttendanceStatus.Present
            });
        }

        if (!await dbContext.Grades.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(grade =>
                    grade.EnrollmentId == enrollmentId &&
                    grade.GradeType == GradeType.Midterm))
        {
            dbContext.Grades.Add(new Grade
            {
                EnrollmentId = enrollmentId,
                GradeType = GradeType.Midterm,
                Score = 85
            });
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task<int> EnsureCourseAsync(int doctorId, string code, string title)
    {
        var existingId = await dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
            .Where(course => course.Code == code)
            .Select(course => course.CourseId)
            .SingleOrDefaultAsync();
        if (existingId != 0)
        {
            return existingId;
        }

        var course = new Course
        {
            DoctorId = doctorId,
            Code = code,
            Title = title,
            CreditHours = 3,
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync();
        return course.CourseId;
    }
}
