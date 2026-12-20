using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Sms.Web.Models;

public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
