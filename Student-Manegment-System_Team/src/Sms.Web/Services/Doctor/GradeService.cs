using Microsoft.EntityFrameworkCore;
using Sms.Web.Common;
using Sms.Web.Common.Extensions;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Models.Enums;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Doctor.Grades;

namespace Sms.Web.Services.Doctors;

public sealed class GradeService(
    AppDbContext dbContext,
    ICurrentUserService currentUserService) : IGradeService
{
    public Task<Result<PagedList<GradeListItemVm>>> GetByCourseAsync(
        int courseId,
        int page,
        int pageSize)
    {
        return GetByCourseAsync(courseId, null, page, pageSize);
    }

    public async Task<Result<PagedList<GradeListItemVm>>> GetByCourseAsync(
        int courseId,
        string? search,
        int page,
        int pageSize)
    {
        var ownership = await VerifyCourseOwnershipAsync(courseId);
        if (!ownership.IsSuccess)
        {
            return Result<PagedList<GradeListItemVm>>.Failure(ownership.Error!);
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var normalizedSearch = search?.Trim();
        var query = dbContext.Grades
            .AsNoTracking()
            .Where(grade => grade.Enrollment.CourseId == courseId);
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(grade =>
                grade.Enrollment.Student.User.FullName.Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        var items = await query
            .OrderBy(grade => grade.Enrollment.Student.User.FullName)
            .ThenBy(grade => grade.GradeType)
            .ThenBy(grade => grade.GradeId)
            .Paginate(page, pageSize)
            .Select(grade => new GradeListItemVm
            {
                GradeId = grade.GradeId,
                EnrollmentId = grade.EnrollmentId,
                StudentName = grade.Enrollment.Student.User.FullName,
                GradeType = grade.GradeType,
                Score = grade.Score
            })
            .ToListAsync();

        return Result<PagedList<GradeListItemVm>>.Success(new PagedList<GradeListItemVm>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public async Task<Result<IReadOnlyList<GradeEnrollmentOptionVm>>> GetEnrollmentOptionsAsync(int courseId)
    {
        var ownership = await VerifyCourseOwnershipAsync(courseId);
        if (!ownership.IsSuccess)
        {
            return Result<IReadOnlyList<GradeEnrollmentOptionVm>>.Failure(ownership.Error!);
        }

        var enrollments = await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.CourseId == courseId)
            .OrderBy(enrollment => enrollment.Student.User.FullName)
            .Select(enrollment => new GradeEnrollmentOptionVm
            {
                EnrollmentId = enrollment.EnrollmentId,
                StudentName = enrollment.Student.User.FullName
            })
            .ToListAsync();

        return Result<IReadOnlyList<GradeEnrollmentOptionVm>>.Success(enrollments);
    }

    public async Task<Result> EnterAsync(int courseId, int enrollmentId, GradeType type, decimal score)
    {
        var ownership = await VerifyCourseOwnershipAsync(courseId);
        if (!ownership.IsSuccess)
        {
            return ownership;
        }

        if (enrollmentId <= 0 || !Enum.IsDefined(type))
        {
            return Result.Failure(ValidationMessages.InvalidRequest);
        }

        if (score is < 0 or > 100)
        {
            return Result.Failure(ValidationMessages.InvalidScore);
        }

        if (!await dbContext.Enrollments.AsNoTracking().AnyAsync(enrollment =>
                enrollment.EnrollmentId == enrollmentId &&
                enrollment.CourseId == courseId))
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        if (await dbContext.Grades
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(grade =>
                    grade.EnrollmentId == enrollmentId &&
                    grade.GradeType == type))
        {
            return Result.Failure(ValidationMessages.DuplicateGrade);
        }

        var grade = new Grade
        {
            EnrollmentId = enrollmentId,
            GradeType = type,
            Score = score
        };
        dbContext.Grades.Add(grade);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsUniqueConstraintViolation(exception))
        {
            dbContext.Entry(grade).State = EntityState.Detached;
            return Result.Failure(ValidationMessages.DuplicateGrade);
        }

        return Result.Success();
    }

    public async Task<Result> UpdateAsync(int gradeId, decimal score)
    {
        if (score is < 0 or > 100)
        {
            return Result.Failure(ValidationMessages.InvalidScore);
        }

        var grade = await dbContext.Grades
            .IgnoreQueryFilters()
            .Include(item => item.Enrollment)
            .FirstOrDefaultAsync(item => item.GradeId == gradeId);
        if (grade is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        var ownership = await VerifyCourseOwnershipAsync(grade.Enrollment.CourseId);
        if (!ownership.IsSuccess)
        {
            return ownership;
        }

        grade.Score = score;
        await dbContext.SaveChangesAsync();
        return Result.Success();
    }

    private async Task<Result> VerifyCourseOwnershipAsync(int courseId)
    {
        if (string.IsNullOrWhiteSpace(currentUserService.UserId))
        {
            return Result.Failure(ValidationMessages.UnauthorizedOwnership);
        }

        var doctorId = await dbContext.Doctors
            .AsNoTracking()
            .Where(doctor => doctor.UserId == currentUserService.UserId)
            .Select(doctor => (int?)doctor.DoctorId)
            .SingleOrDefaultAsync();
        if (doctorId is null)
        {
            return Result.Failure(ValidationMessages.UnauthorizedOwnership);
        }

        var courseDoctorId = await dbContext.Courses
            .AsNoTracking()
            .Where(course => course.CourseId == courseId)
            .Select(course => (int?)course.DoctorId)
            .SingleOrDefaultAsync();
        if (courseDoctorId is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        return courseDoctorId == doctorId
            ? Result.Success()
            : Result.Failure(ValidationMessages.UnauthorizedOwnership);
    }
}
