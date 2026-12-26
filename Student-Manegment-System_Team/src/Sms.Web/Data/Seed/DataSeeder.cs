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
    /// <summary>
    /// The demo timetable ends on this Sunday, with one session a week per course going back
    /// from it. Fixing the date keeps re-seeding idempotent instead of adding a new session
    /// every time the application starts.
    /// </summary>
    private static readonly DateTime LastSessionUtc = new(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc);

    public async Task SeedAsync()
    {
        var doctorIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var courseIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var courseOffsets = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < SeedData.Courses.Length; index++)
        {
            var course = SeedData.Courses[index];
            if (!doctorIds.TryGetValue(course.DoctorEmail, out var doctorId))
            {
                doctorId = await GetDoctorIdAsync(course.DoctorEmail);
                doctorIds[course.DoctorEmail] = doctorId;
            }

            courseIds[course.Code] = await EnsureCourseAsync(doctorId, course.Code, course.Title);
            courseOffsets[course.Code] = index;
        }

        var studentIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var plan in SeedData.EnrollmentPlan)
        {
            if (!studentIds.TryGetValue(plan.StudentEmail, out var studentId))
            {
                studentId = await GetStudentIdAsync(plan.StudentEmail);
                studentIds[plan.StudentEmail] = studentId;
            }

            if (!courseIds.TryGetValue(plan.CourseCode, out var courseId))
            {
                throw new InvalidOperationException($"The seeded course '{plan.CourseCode}' must exist.");
            }

            var enrollmentId = await EnsureEnrollmentAsync(studentId, courseId);
            await EnsureGradeAsync(enrollmentId, GradeType.Midterm, plan.Midterm);
            await EnsureGradeAsync(enrollmentId, GradeType.Final, plan.Final);
            await EnsureAttendanceAsync(
                enrollmentId,
                courseOffsets[plan.CourseCode],
                plan.Present,
                plan.Absent);
        }

        await RetireLegacyCoursesAsync();
    }

    private async Task<int> GetDoctorIdAsync(string email)
    {
        var doctorUser = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"The seeded Doctor account '{email}' does not exist.");
        var doctorId = await dbContext.Doctors.IgnoreQueryFilters().AsNoTracking()
            .Where(doctor => doctor.UserId == doctorUser.Id)
            .Select(doctor => doctor.DoctorId)
            .SingleOrDefaultAsync();
        if (doctorId == 0)
        {
            throw new InvalidOperationException($"The seeded Doctor profile for '{email}' must exist.");
        }

        return doctorId;
    }

    private async Task<int> GetStudentIdAsync(string email)
    {
        var studentUser = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"The seeded Student account '{email}' does not exist.");
        var studentId = await dbContext.Students.IgnoreQueryFilters().AsNoTracking()
            .Where(student => student.UserId == studentUser.Id)
            .Select(student => student.StudentId)
            .SingleOrDefaultAsync();
        if (studentId == 0)
        {
            throw new InvalidOperationException($"The seeded Student profile for '{email}' must exist.");
        }

        return studentId;
    }

    private async Task<int> EnsureCourseAsync(int doctorId, string code, string title)
    {
        var existing = await dbContext.Courses.IgnoreQueryFilters()
            .FirstOrDefaultAsync(course => course.Code == code);
        if (existing is not null)
        {
            if (existing.DoctorId != doctorId)
            {
                existing.DoctorId = doctorId;
                await dbContext.SaveChangesAsync();
            }

            return existing.CourseId;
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

    private async Task EnsureGradeAsync(int enrollmentId, GradeType gradeType, decimal score)
    {
        var existing = await dbContext.Grades.IgnoreQueryFilters()
            .FirstOrDefaultAsync(grade =>
                grade.EnrollmentId == enrollmentId &&
                grade.GradeType == gradeType);
        if (existing is null)
        {
            dbContext.Grades.Add(new Grade
            {
                EnrollmentId = enrollmentId,
                GradeType = gradeType,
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

    private async Task EnsureAttendanceAsync(
        int enrollmentId,
        int weekdayOffset,
        int presentCount,
        int absentCount)
    {
        var total = presentCount + absentCount;
        if (total <= 0)
        {
            return;
        }

        var absentSessions = new HashSet<int>();
        for (var index = 0; index < absentCount; index++)
        {
            absentSessions.Add((int)Math.Floor((index + 1) * (double)total / (absentCount + 1)));
        }

        var existingDates = await dbContext.Attendances.IgnoreQueryFilters().AsNoTracking()
            .Where(attendance => attendance.EnrollmentId == enrollmentId)
            .Select(attendance => attendance.DateUtc)
            .ToListAsync();
        var existing = existingDates.ToHashSet();

        for (var session = 0; session < total; session++)
        {
            var date = LastSessionUtc
                .AddDays(weekdayOffset)
                .AddDays(-7 * (total - 1 - session));
            if (!existing.Add(date))
            {
                continue;
            }

            dbContext.Attendances.Add(new Attendance
            {
                EnrollmentId = enrollmentId,
                DateUtc = date,
                Status = absentSessions.Contains(session)
                    ? AttendanceStatus.Absent
                    : AttendanceStatus.Present
            });
        }

        await dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// CS101 and CS102 came from the first version of the demo data. They are replaced by the
    /// course list above, so they are soft-deleted instead of being left as empty rows.
    /// </summary>
    private async Task RetireLegacyCoursesAsync()
    {
        var retired = await dbContext.Courses.IgnoreQueryFilters()
            .Where(course => SeedData.RetiredCourseCodes.Contains(course.Code) && !course.IsDeleted)
            .ToListAsync();
        if (retired.Count == 0)
        {
            return;
        }

        foreach (var course in retired)
        {
            course.IsDeleted = true;
        }

        await dbContext.SaveChangesAsync();
    }
}
