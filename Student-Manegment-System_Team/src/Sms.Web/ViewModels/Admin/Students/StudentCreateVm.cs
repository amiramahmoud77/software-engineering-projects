using System.ComponentModel.DataAnnotations;
using Sms.Web.Common;

namespace Sms.Web.ViewModels.Admin.Students;

public sealed class StudentCreateVm
{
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

    [Required(ErrorMessage = ValidationMessages.Required)]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}
