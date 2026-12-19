using System.ComponentModel.DataAnnotations;
using Sms.Web.Common;
using Sms.Web.Models.Enums;

namespace Sms.Web.ViewModels.Doctor.Grades;

public sealed class GradeEnterVm
{
    [Range(1, int.MaxValue, ErrorMessage = ValidationMessages.Required)]
    public int CourseId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = ValidationMessages.Required)]
    public int EnrollmentId { get; set; }

    [Required, EnumDataType(typeof(GradeType))]
    public GradeType? GradeType { get; set; }

    [Required, Range(typeof(decimal), "0", "100", ErrorMessage = ValidationMessages.InvalidScore)]
    public decimal? Score { get; set; }
}
