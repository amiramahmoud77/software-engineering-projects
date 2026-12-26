using Sms.Web.Models.Enums;

namespace Sms.Web.ViewModels.Student.Portal;

public sealed class StudentAttendanceVm
{
    public string CourseCode { get; init; } = string.Empty;

    public string CourseTitle { get; init; } = string.Empty;

    public DateTime DateUtc { get; init; }

    public AttendanceStatus Status { get; init; }

    public bool IsPresent => Status == AttendanceStatus.Present;
}
