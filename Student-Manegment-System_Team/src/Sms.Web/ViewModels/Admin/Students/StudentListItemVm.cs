namespace Sms.Web.ViewModels.Admin.Students;

public sealed class StudentListItemVm
{
    public int StudentId { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;
}
