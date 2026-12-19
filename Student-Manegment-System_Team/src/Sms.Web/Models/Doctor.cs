using System.ComponentModel.DataAnnotations;

namespace Sms.Web.Models;

public class Doctor
{
    public int DoctorId { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Department { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
