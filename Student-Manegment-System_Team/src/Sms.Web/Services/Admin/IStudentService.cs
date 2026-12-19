using Sms.Web.Common;
using Sms.Web.ViewModels.Admin.Students;

namespace Sms.Web.Services.Admin;

public interface IStudentService
{
    Task<Result<PagedList<StudentListItemVm>>> GetAllAsync(string? search, int page, int pageSize);

    Task<Result<StudentDetailsVm>> GetByIdAsync(int id);

    Task<Result<StudentDetailsVm>> CreateAsync(StudentCreateVm model);

    Task<Result> UpdateAsync(int id, StudentEditVm model);

    Task<Result> SoftDeleteAsync(int id);

    Task<Result<IReadOnlyList<StudentDropdownItemVm>>> GetAllForDropdownAsync();
}
