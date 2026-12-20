using System.ComponentModel.DataAnnotations;
using Sms.Web.Models.Enums;

namespace Sms.Web.Models;

public class Grade
{
    public int GradeId { get; set; }

    public int EnrollmentId { get; set; }

    public GradeType GradeType { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal Score { get; set; }

    public Enrollment Enrollment { get; set; } = null!;
}
