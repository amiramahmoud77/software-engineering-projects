namespace Sms.Web.ViewModels.Doctor.Courses;

public sealed class AssignedCourseListItemVm
{
    public int CourseId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public int CreditHours { get; init; }

    public int EnrolledStudentsCount { get; init; }
}
