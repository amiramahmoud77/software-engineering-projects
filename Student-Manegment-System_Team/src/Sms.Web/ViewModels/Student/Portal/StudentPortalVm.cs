namespace Sms.Web.ViewModels.Student.Portal;

public sealed class StudentPortalVm
{
    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;

    public IReadOnlyList<StudentCourseVm> Courses { get; init; } = [];

    public IReadOnlyList<StudentGradeVm> Grades { get; init; } = [];

    public IReadOnlyList<StudentAttendanceVm> Attendance { get; init; } = [];

    public int CreditHours => Courses.Sum(course => course.CreditHours);

    public decimal? AverageScore =>
        Grades.Count == 0 ? null : Math.Round(Grades.Average(grade => grade.Score), 2);

    public int PresentCount => Attendance.Count(record => record.IsPresent);

    public int AbsentCount => Attendance.Count(record => !record.IsPresent);
}
