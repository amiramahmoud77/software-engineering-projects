using Sms.Web.Models.Enums;

namespace Sms.Web.ViewModels.Doctor.Attendance;

public sealed class AttendanceListItemVm
{
    public int AttendanceId { get; init; }

    public int EnrollmentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    public DateTime DateUtc { get; init; }

    public AttendanceStatus Status { get; init; }

    public decimal AttendanceScore { get; init; }
}
