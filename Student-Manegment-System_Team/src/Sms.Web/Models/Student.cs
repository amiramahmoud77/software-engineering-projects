using System.ComponentModel.DataAnnotations;

namespace Sms.Web.Models;

public class Student
{
    public int StudentId { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, MaxLength(20), RegularExpression(@"^[\d+\-\s]{7,20}$")]
    public string Phone { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
