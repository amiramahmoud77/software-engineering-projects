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
    private static readonly (string Code, string Title, decimal Score)[] StudentSubjects =
    [
        ("CS201", "بناء الحاسب", 60),
        ("CS202", "تطوير تطبيقات الجوال", 75),
        ("CS203", "هندسة البرمجيات", 65),
        ("CS204", "تحليل الخوارزميات", 55),
        ("CS205", "ادارة البيانات الضخمة", 65)
    ];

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

        await EnsureCourseAsync(doctorId, "CS101", "Introduction to Programming");
        await EnsureCourseAsync(doctorId, "CS102", "Data Structures");
        await RemoveLegacyDemoEnrollmentAsync(studentId);

        foreach (var subject in StudentSubjects)
        {
            var courseId = await EnsureCourseAsync(doctorId, subject.Code, subject.Title);
            var enrollmentId = await EnsureEnrollmentAsync(studentId, courseId);
            await EnsureFinalGradeAsync(enrollmentId, subject.Score);
        }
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

    private async Task<int> EnsureEnrollmentAsync(int studentId, int courseId)
    {
        var existingId = await dbContext.Enrollments.IgnoreQueryFilters().AsNoTracking()
            .Where(enrollment =>
                enrollment.StudentId == studentId &&
                enrollment.CourseId == courseId)
            .Select(enrollment => enrollment.EnrollmentId)
            .SingleOrDefaultAsync();
        if (existingId != 0)
        {
            return existingId;
        }

        var enrollment = new Enrollment
        {
            StudentId = studentId,
            CourseId = courseId,
            EnrollDateUtc = DateTime.UtcNow
        };
        dbContext.Enrollments.Add(enrollment);
        await dbContext.SaveChangesAsync();
        return enrollment.EnrollmentId;
    }

    private async Task EnsureFinalGradeAsync(int enrollmentId, decimal score)
    {
        var existing = await dbContext.Grades.IgnoreQueryFilters()
            .FirstOrDefaultAsync(grade =>
                grade.EnrollmentId == enrollmentId &&
                grade.GradeType == GradeType.Final);
        if (existing is null)
        {
            dbContext.Grades.Add(new Grade
            {
                EnrollmentId = enrollmentId,
                GradeType = GradeType.Final,
                Score = score
            });
            await dbContext.SaveChangesAsync();
            return;
        }

        if (existing.Score != score)
        {
            existing.Score = score;
            await dbContext.SaveChangesAsync();
        }
    }

    private async Task RemoveLegacyDemoEnrollmentAsync(int studentId)
    {
        var legacyCourseIds = await dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
            .Where(course => course.Code == "CS101" || course.Code == "CS102")
            .Select(course => course.CourseId)
            .ToListAsync();
        if (legacyCourseIds.Count == 0)
        {
            return;
        }

        var legacyEnrollmentIds = await dbContext.Enrollments.IgnoreQueryFilters().AsNoTracking()
            .Where(enrollment =>
                enrollment.StudentId == studentId &&
                legacyCourseIds.Contains(enrollment.CourseId))
            .Select(enrollment => enrollment.EnrollmentId)
            .ToListAsync();
        if (legacyEnrollmentIds.Count == 0)
        {
            return;
        }

        var grades = await dbContext.Grades.IgnoreQueryFilters()
            .Where(grade => legacyEnrollmentIds.Contains(grade.EnrollmentId))
            .ToListAsync();
        var attendances = await dbContext.Attendances.IgnoreQueryFilters()
            .Where(attendance => legacyEnrollmentIds.Contains(attendance.EnrollmentId))
            .ToListAsync();
        var enrollments = await dbContext.Enrollments.IgnoreQueryFilters()
            .Where(enrollment => legacyEnrollmentIds.Contains(enrollment.EnrollmentId))
            .ToListAsync();

        dbContext.Grades.RemoveRange(grades);
        dbContext.Attendances.RemoveRange(attendances);
        dbContext.Enrollments.RemoveRange(enrollments);
        await dbContext.SaveChangesAsync();
    }
}
