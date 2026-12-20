using Microsoft.EntityFrameworkCore;
using Sms.Web.Common;
using Sms.Web.Common.Extensions;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Admin.Courses;

namespace Sms.Web.Services.Admin;

public sealed class CourseService(AppDbContext dbContext) : ICourseService
{
    public async Task<Result<PagedList<CourseListItemVm>>> GetAllAsync(
        string? search,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var normalizedSearch = search?.Trim();
        var query = dbContext.Courses
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(course => !course.IsDeleted);
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(course =>
                course.Code.Contains(normalizedSearch) ||
                course.Title.Contains(normalizedSearch) ||
                course.Doctor.User.FullName.Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        var items = await query
            .OrderBy(course => course.Code)
            .ThenBy(course => course.CourseId)
            .Paginate(page, pageSize)
            .Select(course => new CourseListItemVm
            {
                CourseId = course.CourseId,
                Code = course.Code,
                Title = course.Title,
                CreditHours = course.CreditHours,
                DoctorName = course.Doctor.User.FullName
            })
            .ToListAsync();

        return Result<PagedList<CourseListItemVm>>.Success(new PagedList<CourseListItemVm>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public async Task<Result<CourseDetailsVm>> GetByIdAsync(int id)
    {
        var course = await dbContext.Courses
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(item => item.CourseId == id && !item.IsDeleted)
            .Select(item => new CourseDetailsVm
            {
                CourseId = item.CourseId,
                Code = item.Code,
                Title = item.Title,
                CreditHours = item.CreditHours,
                DoctorId = item.DoctorId,
                DoctorName = item.Doctor.User.FullName,
                EnrolledStudentsCount = item.Enrollments.Count(enrollment =>
                    !enrollment.Student.IsDeleted &&
                    !enrollment.Course.IsDeleted),
                CreatedAtUtc = item.CreatedAtUtc
            })
            .FirstOrDefaultAsync();

        return course is null
            ? Result<CourseDetailsVm>.Failure(ValidationMessages.NotFound)
            : Result<CourseDetailsVm>.Success(course);
    }

    public async Task<Result<CourseDetailsVm>> CreateAsync(CourseCreateVm model)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.Code = model.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        model.Title = model.Title?.Trim() ?? string.Empty;

        var validationError = Validate(model.Code, model.Title, model.CreditHours);
        if (validationError is not null)
        {
            return Result<CourseDetailsVm>.Failure(validationError);
        }

        if (!await IsActiveDoctorAsync(model.DoctorId))
        {
            return Result<CourseDetailsVm>.Failure(ValidationMessages.InvalidDoctor);
        }

        if (await dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(course => course.Code == model.Code))
        {
            return Result<CourseDetailsVm>.Failure(ValidationMessages.DuplicateCode);
        }

        var course = new Course
        {
            Code = model.Code,
            Title = model.Title,
            CreditHours = model.CreditHours,
            DoctorId = model.DoctorId,
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.Courses.Add(course);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsUniqueConstraintViolation(exception))
        {
            return Result<CourseDetailsVm>.Failure(ValidationMessages.DuplicateCode);
        }

        return Result<CourseDetailsVm>.Success(new CourseDetailsVm
        {
            CourseId = course.CourseId,
            Code = course.Code,
            Title = course.Title,
            CreditHours = course.CreditHours,
            DoctorId = course.DoctorId,
            DoctorName = await dbContext.Doctors.AsNoTracking()
                .Where(doctor => doctor.DoctorId == course.DoctorId)
                .Select(doctor => doctor.User.FullName)
                .SingleAsync(),
            EnrolledStudentsCount = 0,
            CreatedAtUtc = course.CreatedAtUtc
        });
    }

    public async Task<Result> UpdateAsync(int id, CourseEditVm model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.CourseId != id)
        {
            return Result.Failure(ValidationMessages.InvalidRequest);
        }

        model.Code = model.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        model.Title = model.Title?.Trim() ?? string.Empty;
        var validationError = Validate(model.Code, model.Title, model.CreditHours);
        if (validationError is not null)
        {
            return Result.Failure(validationError);
        }

        var course = await dbContext.Courses.FirstOrDefaultAsync(item => item.CourseId == id);
        if (course is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        if (!await IsActiveDoctorAsync(model.DoctorId))
        {
            return Result.Failure(ValidationMessages.InvalidDoctor);
        }

        if (await dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(item => item.CourseId != id && item.Code == model.Code))
        {
            return Result.Failure(ValidationMessages.DuplicateCode);
        }

        course.Code = model.Code;
        course.Title = model.Title;
        course.CreditHours = model.CreditHours;
        course.DoctorId = model.DoctorId;
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsUniqueConstraintViolation(exception))
        {
            return Result.Failure(ValidationMessages.DuplicateCode);
        }

        return Result.Success();
    }

    public async Task<Result> SoftDeleteAsync(int id)
    {
        var course = await dbContext.Courses.FirstOrDefaultAsync(item => item.CourseId == id);
        if (course is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        if (await dbContext.Enrollments
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(enrollment => enrollment.CourseId == id))
        {
            return Result.Failure(ValidationMessages.CourseHasEnrollments);
        }

        course.IsDeleted = true;
        await dbContext.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<CourseDropdownItemVm>>> GetAllForDropdownAsync()
    {
        var courses = await dbContext.Courses
            .AsNoTracking()
            .OrderBy(course => course.Code)
            .Select(course => new CourseDropdownItemVm
            {
                CourseId = course.CourseId,
                Code = course.Code,
                Title = course.Title
            })
            .ToListAsync();

        return Result<IReadOnlyList<CourseDropdownItemVm>>.Success(courses);
    }

    private async Task<bool> IsActiveDoctorAsync(int doctorId)
    {
        return await dbContext.Doctors
            .AsNoTracking()
            .AnyAsync(doctor => doctor.DoctorId == doctorId);
    }

    private static string? Validate(string code, string title, int creditHours)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 20)
        {
            return ValidationMessages.InvalidCourseCode;
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            return ValidationMessages.InvalidCourseTitle;
        }

        return creditHours is < 1 or > 6 ? ValidationMessages.InvalidCreditHours : null;
    }
}
