using System.ComponentModel.DataAnnotations;
using Sms.Web.Common;

namespace Sms.Web.ViewModels.Admin.Students;

public sealed class StudentEditVm
{
    [Range(1, int.MaxValue)]
    public int StudentId { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(100, ErrorMessage = ValidationMessages.InvalidFullName)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [EmailAddress(ErrorMessage = ValidationMessages.InvalidEmail)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(20)]
    [RegularExpression(@"^[\d+\-\s]{7,20}$", ErrorMessage = ValidationMessages.InvalidPhone)]
    public string Phone { get; set; } = string.Empty;
}
