using Sms.Web.Common;
using Sms.Web.ViewModels.Doctor.Courses;

namespace Sms.Web.ViewModels.Doctor.Attendance;

public sealed class AttendancePageVm
{
    public int? CourseId { get; init; }

    public IReadOnlyList<AssignedCourseListItemVm> Courses { get; init; } = Array.Empty<AssignedCourseListItemVm>();

    public IReadOnlyList<AttendanceEnrollmentOptionVm> Enrollments { get; init; } =
        Array.Empty<AttendanceEnrollmentOptionVm>();

    public PagedList<AttendanceListItemVm> Attendance { get; init; } = new();

    public AttendanceRecordVm NewAttendance { get; init; } = new()
    {
        DateUtc = DateTime.UtcNow.Date,
        Status = Sms.Web.Models.Enums.AttendanceStatus.Present
    };
}
