using Microsoft.EntityFrameworkCore;
using Sms.Web.Common;
using Sms.Web.Common.Extensions;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Admin.Enrollments;

namespace Sms.Web.Services.Admin;

public sealed class EnrollmentService(AppDbContext dbContext) : IEnrollmentService
{
    public async Task<Result<PagedList<EnrollmentListItemVm>>> GetAllAsync(
        string? search,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var normalizedSearch = search?.Trim();
        var query = dbContext.Enrollments.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(enrollment =>
                enrollment.Student.User.FullName.Contains(normalizedSearch) ||
                enrollment.Course.Code.Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        var items = await query
            .OrderBy(enrollment => enrollment.Student.User.FullName)
            .ThenBy(enrollment => enrollment.Course.Code)
            .ThenBy(enrollment => enrollment.EnrollmentId)
            .Paginate(page, pageSize)
            .Select(enrollment => new EnrollmentListItemVm
            {
                EnrollmentId = enrollment.EnrollmentId,
                StudentId = enrollment.StudentId,
                StudentName = enrollment.Student.User.FullName,
                CourseId = enrollment.CourseId,
                CourseCode = enrollment.Course.Code,
                EnrollDateUtc = enrollment.EnrollDateUtc
            })
            .ToListAsync();

        return Result<PagedList<EnrollmentListItemVm>>.Success(new PagedList<EnrollmentListItemVm>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public async Task<Result<EnrollmentListItemVm>> CreateAsync(int studentId, int courseId)
    {
        if (studentId <= 0 || courseId <= 0)
        {
            return Result<EnrollmentListItemVm>.Failure(ValidationMessages.InvalidRequest);
        }

        if (!await dbContext.Students.AsNoTracking().AnyAsync(student => student.StudentId == studentId) ||
            !await dbContext.Courses.AsNoTracking().AnyAsync(course => course.CourseId == courseId))
        {
            return Result<EnrollmentListItemVm>.Failure(ValidationMessages.NotFound);
        }

        if (await dbContext.Enrollments
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(enrollment =>
                    enrollment.StudentId == studentId && enrollment.CourseId == courseId))
        {
            return Result<EnrollmentListItemVm>.Failure(ValidationMessages.DuplicateEnrollment);
        }

        var enrollment = new Enrollment
        {
            StudentId = studentId,
            CourseId = courseId,
            EnrollDateUtc = DateTime.UtcNow
        };
        dbContext.Enrollments.Add(enrollment);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsUniqueConstraintViolation(exception))
        {
            dbContext.Entry(enrollment).State = EntityState.Detached;
            return Result<EnrollmentListItemVm>.Failure(ValidationMessages.DuplicateEnrollment);
        }

        var created = await dbContext.Enrollments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(item => item.EnrollmentId == enrollment.EnrollmentId)
            .Select(item => new EnrollmentListItemVm
            {
                EnrollmentId = item.EnrollmentId,
                StudentId = item.StudentId,
                StudentName = item.Student.User.FullName,
                CourseId = item.CourseId,
                CourseCode = item.Course.Code,
                EnrollDateUtc = item.EnrollDateUtc
            })
            .SingleAsync();

        return Result<EnrollmentListItemVm>.Success(created);
    }

    public async Task<Result> RemoveAsync(int enrollmentId)
    {
        var enrollment = await dbContext.Enrollments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.EnrollmentId == enrollmentId);
        if (enrollment is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        var hasAttendance = await dbContext.Attendances
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(attendance => attendance.EnrollmentId == enrollmentId);
        var hasGrades = await dbContext.Grades
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(grade => grade.EnrollmentId == enrollmentId);
        if (hasAttendance || hasGrades)
        {
            return Result.Failure(ValidationMessages.EnrollmentHasAcademicRecords);
        }

        dbContext.Enrollments.Remove(enrollment);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsForeignKeyConstraintViolation(exception))
        {
            dbContext.Entry(enrollment).State = EntityState.Unchanged;
            return Result.Failure(ValidationMessages.EnrollmentHasAcademicRecords);
        }

        return Result.Success();
    }
}
