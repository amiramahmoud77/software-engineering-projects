using Sms.Web.Common;
using Sms.Web.ViewModels.Doctor.Courses;

namespace Sms.Web.Services.Doctors;

public interface IDoctorCourseService
{
    Task<PagedList<AssignedCourseListItemVm>> GetAssignedCoursesAsync(int page, int pageSize);

    Task<PagedList<AssignedCourseListItemVm>> GetAssignedCoursesAsync(
        string? search,
        int page,
        int pageSize);

    Task<Result<PagedList<StudentListItemVm>>> GetCourseStudentsAsync(
        int courseId,
        int page,
        int pageSize);
}
