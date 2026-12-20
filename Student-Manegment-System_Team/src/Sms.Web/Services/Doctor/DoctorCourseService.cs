using Microsoft.EntityFrameworkCore;
using Sms.Web.Common;
using Sms.Web.Common.Extensions;
using Sms.Web.Data;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Doctor.Courses;

namespace Sms.Web.Services.Doctors;

public sealed class DoctorCourseService(
    AppDbContext dbContext,
    ICurrentUserService currentUserService) : IDoctorCourseService
{
    public Task<PagedList<AssignedCourseListItemVm>> GetAssignedCoursesAsync(int page, int pageSize)
    {
        return GetAssignedCoursesAsync(null, page, pageSize);
    }

    public async Task<PagedList<AssignedCourseListItemVm>> GetAssignedCoursesAsync(
        string? search,
        int page,
        int pageSize)
    {
        var doctorId = await GetCurrentDoctorIdAsync();
        if (doctorId is null)
        {
            throw new InvalidOperationException("The authenticated user does not have an active doctor profile.");
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var normalizedSearch = search?.Trim();
        var query = dbContext.Courses
            .AsNoTracking()
            .Where(course => course.DoctorId == doctorId.Value);
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(course =>
                course.Code.Contains(normalizedSearch) ||
                course.Title.Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        var items = await query
            .OrderBy(course => course.Code)
            .ThenBy(course => course.CourseId)
            .Paginate(page, pageSize)
            .Select(course => new AssignedCourseListItemVm
            {
                CourseId = course.CourseId,
                Code = course.Code,
                Title = course.Title,
                CreditHours = course.CreditHours,
                EnrolledStudentsCount = course.Enrollments.Count()
            })
            .ToListAsync();

        return new PagedList<AssignedCourseListItemVm>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Result<PagedList<StudentListItemVm>>> GetCourseStudentsAsync(
        int courseId,
        int page,
        int pageSize)
    {
        var doctorId = await GetCurrentDoctorIdAsync();
        if (doctorId is null)
        {
            return Result<PagedList<StudentListItemVm>>.Failure(ValidationMessages.UnauthorizedOwnership);
        }

        var course = await dbContext.Courses
            .AsNoTracking()
            .Where(item => item.CourseId == courseId)
            .Select(item => new { item.CourseId, item.DoctorId })
            .FirstOrDefaultAsync();
        if (course is null)
        {
            return Result<PagedList<StudentListItemVm>>.Failure(ValidationMessages.NotFound);
        }

        if (course.DoctorId != doctorId.Value)
        {
            return Result<PagedList<StudentListItemVm>>.Failure(ValidationMessages.UnauthorizedOwnership);
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.CourseId == courseId);
        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        var students = await query
            .OrderBy(enrollment => enrollment.Student.User.FullName)
            .ThenBy(enrollment => enrollment.StudentId)
            .Paginate(page, pageSize)
            .Select(enrollment => new StudentListItemVm
            {
                EnrollmentId = enrollment.EnrollmentId,
                StudentId = enrollment.StudentId,
                FullName = enrollment.Student.User.FullName
            })
            .ToListAsync();

        return Result<PagedList<StudentListItemVm>>.Success(new PagedList<StudentListItemVm>
        {
            Items = students,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    private async Task<int?> GetCurrentDoctorIdAsync()
    {
        if (string.IsNullOrWhiteSpace(currentUserService.UserId))
        {
            return null;
        }

        return await dbContext.Doctors
            .AsNoTracking()
            .Where(doctor => doctor.UserId == currentUserService.UserId)
            .Select(doctor => (int?)doctor.DoctorId)
            .SingleOrDefaultAsync();
    }
}
