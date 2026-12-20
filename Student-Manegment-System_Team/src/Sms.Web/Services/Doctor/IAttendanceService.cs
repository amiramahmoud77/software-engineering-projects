using Sms.Web.Common;
using Sms.Web.Models.Enums;
using Sms.Web.ViewModels.Doctor.Attendance;

namespace Sms.Web.Services.Doctors;

public interface IAttendanceService
{
    Task<Result<PagedList<AttendanceListItemVm>>> GetByCourseAsync(
        int courseId,
        int page,
        int pageSize);

    Task<Result<PagedList<AttendanceListItemVm>>> GetByCourseAsync(
        int courseId,
        string? search,
        int page,
        int pageSize);

    Task<Result<IReadOnlyList<AttendanceEnrollmentOptionVm>>> GetEnrollmentOptionsAsync(int courseId);

    Task<Result> RecordAsync(
        int courseId,
        int enrollmentId,
        DateTime dateUtc,
        AttendanceStatus status);

    Task<Result> UpdateAsync(int attendanceId, AttendanceStatus status);
}
