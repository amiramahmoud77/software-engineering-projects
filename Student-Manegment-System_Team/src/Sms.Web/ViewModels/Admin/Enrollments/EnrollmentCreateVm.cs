using System.ComponentModel.DataAnnotations;
using Sms.Web.Common;

namespace Sms.Web.ViewModels.Admin.Enrollments;

public sealed class EnrollmentCreateVm
{
    [Range(1, int.MaxValue, ErrorMessage = ValidationMessages.Required)]
    public int StudentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = ValidationMessages.Required)]
    public int CourseId { get; set; }
}
