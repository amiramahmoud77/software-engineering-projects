namespace Sms.Web.ViewModels.Doctor.Courses;

public sealed class StudentListItemVm
{
    public int EnrollmentId { get; init; }

    public int StudentId { get; init; }

    public string FullName { get; init; } = string.Empty;
}
