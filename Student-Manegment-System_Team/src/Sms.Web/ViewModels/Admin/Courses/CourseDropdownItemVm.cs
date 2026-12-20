namespace Sms.Web.ViewModels.Admin.Courses;

public sealed class CourseDropdownItemVm
{
    public int CourseId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string DisplayName => $"{Code} - {Title}";
}
