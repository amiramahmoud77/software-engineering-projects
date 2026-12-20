using Sms.Web.Common;
using Sms.Web.ViewModels.Admin.Enrollments;

namespace Sms.Web.Services.Admin;

public interface IEnrollmentService
{
    Task<Result<PagedList<EnrollmentListItemVm>>> GetAllAsync(string? search, int page, int pageSize);

    Task<Result<EnrollmentListItemVm>> CreateAsync(int studentId, int courseId);

    Task<Result> RemoveAsync(int enrollmentId);
}
