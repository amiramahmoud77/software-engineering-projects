using System.ComponentModel.DataAnnotations;
using Sms.Web.Models.Enums;

namespace Sms.Web.Models;

public class Attendance
{
    public int AttendanceId { get; set; }

    public int EnrollmentId { get; set; }

    [Required]
    public DateTime DateUtc { get; set; }

    public AttendanceStatus Status { get; set; }

    public Enrollment Enrollment { get; set; } = null!;
}
