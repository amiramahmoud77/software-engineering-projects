using Sms.Web.Common;

namespace Sms.Web.ViewModels.Doctor.Courses;

public sealed class CourseStudentsVm
{
    public int CourseId { get; init; }

    public PagedList<StudentListItemVm> Students { get; init; } = new();
}
