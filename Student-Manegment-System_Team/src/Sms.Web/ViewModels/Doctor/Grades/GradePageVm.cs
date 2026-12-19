using Sms.Web.Common;
using Sms.Web.ViewModels.Doctor.Courses;

namespace Sms.Web.ViewModels.Doctor.Grades;

public sealed class GradePageVm
{
    public int? CourseId { get; init; }

    public IReadOnlyList<AssignedCourseListItemVm> Courses { get; init; } = [];

    public IReadOnlyList<GradeEnrollmentOptionVm> Enrollments { get; init; } = [];

    public PagedList<GradeListItemVm> Grades { get; init; } = new();

    public GradeEnterVm NewGrade { get; init; } = new();
}
