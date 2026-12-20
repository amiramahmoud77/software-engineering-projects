namespace Sms.Web.ViewModels.Admin.Enrollments;

public sealed class EnrollmentListItemVm
{
    public int EnrollmentId { get; init; }

    public int StudentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    public int CourseId { get; init; }

    public string CourseCode { get; init; } = string.Empty;

    public DateTime EnrollDateUtc { get; init; }
}
