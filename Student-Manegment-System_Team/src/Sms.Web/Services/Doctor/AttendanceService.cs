using Microsoft.EntityFrameworkCore;
using Sms.Web.Common;
using Sms.Web.Common.Extensions;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Models.Enums;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Doctor.Attendance;

namespace Sms.Web.Services.Doctors;

public sealed class AttendanceService(
    AppDbContext dbContext,
    ICurrentUserService currentUserService) : IAttendanceService
{
    public Task<Result<PagedList<AttendanceListItemVm>>> GetByCourseAsync(
        int courseId,
        int page,
        int pageSize)
    {
        return GetByCourseAsync(courseId, null, page, pageSize);
    }

    public async Task<Result<PagedList<AttendanceListItemVm>>> GetByCourseAsync(
        int courseId,
        string? search,
        int page,
        int pageSize)
    {
        var ownership = await VerifyCourseOwnershipAsync(courseId);
        if (!ownership.IsSuccess)
        {
            return Result<PagedList<AttendanceListItemVm>>.Failure(ownership.Error!);
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var normalizedSearch = search?.Trim();
        var query = dbContext.Attendances
            .AsNoTracking()
            .Where(attendance => attendance.Enrollment.CourseId == courseId);
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(attendance =>
                attendance.Enrollment.Student.User.FullName.Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        var rows = await query
            .OrderByDescending(attendance => attendance.DateUtc)
            .ThenBy(attendance => attendance.Enrollment.Student.User.FullName)
            .ThenBy(attendance => attendance.AttendanceId)
            .Paginate(page, pageSize)
            .Select(attendance => new
            {
                attendance.AttendanceId,
                attendance.EnrollmentId,
                StudentName = attendance.Enrollment.Student.User.FullName,
                attendance.DateUtc,
                attendance.Status,
                TotalSessions = attendance.Enrollment.Attendances.Count(),
                PresentCount = attendance.Enrollment.Attendances.Count(
                    item => item.Status == AttendanceStatus.Present)
            })
            .ToListAsync();
        var items = rows.Select(row => new AttendanceListItemVm
        {
            AttendanceId = row.AttendanceId,
            EnrollmentId = row.EnrollmentId,
            StudentName = row.StudentName,
            DateUtc = row.DateUtc,
            Status = row.Status,
            AttendanceScore = row.TotalSessions == 0
                ? 0
                : Math.Round((decimal)row.PresentCount / row.TotalSessions * 100m, 2)
        }).ToList();

        return Result<PagedList<AttendanceListItemVm>>.Success(new PagedList<AttendanceListItemVm>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public async Task<Result<IReadOnlyList<AttendanceEnrollmentOptionVm>>> GetEnrollmentOptionsAsync(int courseId)
    {
        var ownership = await VerifyCourseOwnershipAsync(courseId);
        if (!ownership.IsSuccess)
        {
            return Result<IReadOnlyList<AttendanceEnrollmentOptionVm>>.Failure(ownership.Error!);
        }

        var enrollments = await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.CourseId == courseId)
            .OrderBy(enrollment => enrollment.Student.User.FullName)
            .Select(enrollment => new AttendanceEnrollmentOptionVm
            {
                EnrollmentId = enrollment.EnrollmentId,
                StudentName = enrollment.Student.User.FullName
            })
            .ToListAsync();

        return Result<IReadOnlyList<AttendanceEnrollmentOptionVm>>.Success(enrollments);
    }

    public async Task<Result> RecordAsync(
        int courseId,
        int enrollmentId,
        DateTime dateUtc,
        AttendanceStatus status)
    {
        var ownership = await VerifyCourseOwnershipAsync(courseId);
        if (!ownership.IsSuccess)
        {
            return ownership;
        }

        if (enrollmentId <= 0 || !Enum.IsDefined(status))
        {
            return Result.Failure(ValidationMessages.InvalidRequest);
        }

        var normalizedDateUtc = DateTime.SpecifyKind(dateUtc.Date, DateTimeKind.Utc);
        if (normalizedDateUtc > DateTime.UtcNow.Date)
        {
            return Result.Failure(ValidationMessages.FutureAttendanceDate);
        }

        if (!await dbContext.Enrollments.AsNoTracking().AnyAsync(enrollment =>
                enrollment.EnrollmentId == enrollmentId &&
                enrollment.CourseId == courseId))
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        if (await dbContext.Attendances
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(attendance =>
                    attendance.EnrollmentId == enrollmentId &&
                    attendance.DateUtc == normalizedDateUtc))
        {
            return Result.Failure(ValidationMessages.DuplicateAttendance);
        }

        var attendance = new Attendance
        {
            EnrollmentId = enrollmentId,
            DateUtc = normalizedDateUtc,
            Status = status
        };
        dbContext.Attendances.Add(attendance);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsUniqueConstraintViolation(exception))
        {
            dbContext.Entry(attendance).State = EntityState.Detached;
            return Result.Failure(ValidationMessages.DuplicateAttendance);
        }

        return Result.Success();
    }

    public async Task<Result> UpdateAsync(int attendanceId, AttendanceStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            return Result.Failure(ValidationMessages.InvalidAttendanceStatus);
        }

        var attendance = await dbContext.Attendances
            .IgnoreQueryFilters()
            .Include(item => item.Enrollment)
            .FirstOrDefaultAsync(item => item.AttendanceId == attendanceId);
        if (attendance is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        var ownership = await VerifyCourseOwnershipAsync(attendance.Enrollment.CourseId);
        if (!ownership.IsSuccess)
        {
            return ownership;
        }

        attendance.Status = status;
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
