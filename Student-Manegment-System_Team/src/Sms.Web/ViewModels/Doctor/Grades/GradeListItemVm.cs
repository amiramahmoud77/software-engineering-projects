using Sms.Web.Models.Enums;

namespace Sms.Web.ViewModels.Doctor.Grades;

public sealed class GradeListItemVm
{
    public int GradeId { get; init; }

    public int EnrollmentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    public GradeType GradeType { get; init; }

    public decimal Score { get; init; }
}
