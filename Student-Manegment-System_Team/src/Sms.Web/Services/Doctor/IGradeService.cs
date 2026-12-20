using Sms.Web.Common;
using Sms.Web.Models.Enums;
using Sms.Web.ViewModels.Doctor.Grades;

namespace Sms.Web.Services.Doctors;

public interface IGradeService
{
    Task<Result<PagedList<GradeListItemVm>>> GetByCourseAsync(
        int courseId,
        int page,
        int pageSize);

    Task<Result<PagedList<GradeListItemVm>>> GetByCourseAsync(
        int courseId,
        string? search,
        int page,
        int pageSize);

    Task<Result<IReadOnlyList<GradeEnrollmentOptionVm>>> GetEnrollmentOptionsAsync(int courseId);

    Task<Result> EnterAsync(int courseId, int enrollmentId, GradeType type, decimal score);

    Task<Result> UpdateAsync(int gradeId, decimal score);
}
