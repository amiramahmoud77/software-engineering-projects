using System.ComponentModel.DataAnnotations;

namespace Sms.Web.Models;

public class Course
{
    public int CourseId { get; set; }

    public int DoctorId { get; set; }

    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 6)]
    public int CreditHours { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Doctor Doctor { get; set; } = null!;

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
