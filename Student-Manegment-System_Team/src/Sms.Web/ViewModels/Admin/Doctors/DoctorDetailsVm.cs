namespace Sms.Web.ViewModels.Admin.Doctors;

public sealed class DoctorDetailsVm
{
    public int DoctorId { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Department { get; init; } = string.Empty;

    public DateTime CreatedAtUtc { get; init; }
}
