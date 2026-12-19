using System.ComponentModel.DataAnnotations;
using Sms.Web.Common;
using Sms.Web.Models.Enums;

namespace Sms.Web.ViewModels.Doctor.Attendance;

public sealed class AttendanceUpdateVm
{
    [Range(1, int.MaxValue, ErrorMessage = ValidationMessages.Required)]
    public int CourseId { get; set; }

    [Required, EnumDataType(typeof(AttendanceStatus), ErrorMessage = ValidationMessages.InvalidAttendanceStatus)]
    public AttendanceStatus? Status { get; set; }
}
