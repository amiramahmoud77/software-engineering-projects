using Sms.Web.Common;
using Sms.Web.ViewModels.Admin.Doctors;

namespace Sms.Web.Services.Admin;

public interface IDoctorService
{
    Task<Result<PagedList<DoctorListItemVm>>> GetAllAsync(string? search, int page, int pageSize);

    Task<Result<DoctorDetailsVm>> GetByIdAsync(int id);

    Task<Result<DoctorDetailsVm>> CreateAsync(DoctorCreateVm model);

    Task<Result> UpdateAsync(int id, DoctorEditVm model);

    Task<Result> SoftDeleteAsync(int id);

    Task<Result<IReadOnlyList<DoctorDropdownItemVm>>> GetAllForDropdownAsync();
}
