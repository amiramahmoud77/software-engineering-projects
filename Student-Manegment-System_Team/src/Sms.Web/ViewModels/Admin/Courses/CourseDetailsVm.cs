namespace Sms.Web.ViewModels.Admin.Courses;

public sealed class CourseDetailsVm
{
    public int CourseId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public int CreditHours { get; init; }

    public int DoctorId { get; init; }

    public string DoctorName { get; init; } = string.Empty;

    public int EnrolledStudentsCount { get; init; }

    public DateTime CreatedAtUtc { get; init; }
}
