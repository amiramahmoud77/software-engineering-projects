using Sms.Web.Common;
using Sms.Web.ViewModels.Student.Portal;

namespace Sms.Web.Services.Students;

public interface IStudentPortalService
{
    Task<Result<StudentPortalVm>> GetPortalAsync();
}
