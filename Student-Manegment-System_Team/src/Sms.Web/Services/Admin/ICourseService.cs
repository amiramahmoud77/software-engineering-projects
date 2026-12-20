using Sms.Web.Common;
using Sms.Web.ViewModels.Admin.Courses;

namespace Sms.Web.Services.Admin;

public interface ICourseService
{
    Task<Result<PagedList<CourseListItemVm>>> GetAllAsync(string? search, int page, int pageSize);

    Task<Result<CourseDetailsVm>> GetByIdAsync(int id);

    Task<Result<CourseDetailsVm>> CreateAsync(CourseCreateVm model);

    Task<Result> UpdateAsync(int id, CourseEditVm model);

    Task<Result> SoftDeleteAsync(int id);

    Task<Result<IReadOnlyList<CourseDropdownItemVm>>> GetAllForDropdownAsync();
}
