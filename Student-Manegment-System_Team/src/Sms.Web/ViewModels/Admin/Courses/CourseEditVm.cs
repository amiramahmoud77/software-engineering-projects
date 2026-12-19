using System.ComponentModel.DataAnnotations;
using Sms.Web.Common;

namespace Sms.Web.ViewModels.Admin.Courses;

public sealed class CourseEditVm
{
    [Range(1, int.MaxValue)]
    public int CourseId { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(20, ErrorMessage = ValidationMessages.InvalidCourseCode)]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(200, ErrorMessage = ValidationMessages.InvalidCourseTitle)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 6, ErrorMessage = ValidationMessages.InvalidCreditHours)]
    public int CreditHours { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = ValidationMessages.InvalidDoctor)]
    public int DoctorId { get; set; }
}
