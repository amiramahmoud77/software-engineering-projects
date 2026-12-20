using System.ComponentModel.DataAnnotations;
using Sms.Web.Common;

namespace Sms.Web.ViewModels.Doctor.Grades;

public sealed class GradeUpdateVm
{
    public int CourseId { get; set; }

    [Required, Range(typeof(decimal), "0", "100", ErrorMessage = ValidationMessages.InvalidScore)]
    public decimal? Score { get; set; }
}
