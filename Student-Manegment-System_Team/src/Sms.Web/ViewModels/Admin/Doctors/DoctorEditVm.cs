using System.ComponentModel.DataAnnotations;
using Sms.Web.Common;

namespace Sms.Web.ViewModels.Admin.Doctors;

public sealed class DoctorEditVm
{
    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(100, ErrorMessage = ValidationMessages.InvalidFullName)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [EmailAddress(ErrorMessage = ValidationMessages.InvalidEmail)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(100, ErrorMessage = ValidationMessages.InvalidDepartment)]
    public string Department { get; set; } = string.Empty;
}
