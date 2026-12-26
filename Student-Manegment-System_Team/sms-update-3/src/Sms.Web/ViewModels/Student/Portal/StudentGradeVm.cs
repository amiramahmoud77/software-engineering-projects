using Sms.Web.Models.Enums;

namespace Sms.Web.ViewModels.Student.Portal;

public sealed class StudentGradeVm
{
    public string CourseCode { get; init; } = string.Empty;

    public string CourseTitle { get; init; } = string.Empty;

    public GradeType GradeType { get; init; }

    public decimal Score { get; init; }
}
