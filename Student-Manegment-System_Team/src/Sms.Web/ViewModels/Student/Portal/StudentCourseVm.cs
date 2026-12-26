namespace Sms.Web.ViewModels.Student.Portal;

public sealed class StudentCourseVm
{
    public int CourseId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public int CreditHours { get; init; }

    public string DoctorName { get; init; } = string.Empty;

    public DateTime EnrolledOnUtc { get; init; }
}
