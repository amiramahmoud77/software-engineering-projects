namespace Sms.Web.Common;

public static class ValidationMessages
{
    public const string Required = "This field is required.";
    public const string InvalidFullName = "Please enter a valid full name.";
    public const string InvalidEmail = "Please enter a valid email address.";
    public const string InvalidPhone = "Please enter a valid phone number.";
    public const string InvalidDepartment = "Please enter a valid department.";
    public const string InvalidCourseCode = "Please enter a valid course code.";
    public const string InvalidCourseTitle = "Please enter a valid course title.";
    public const string InvalidCreditHours = "Credit hours must be between 1 and 6.";
    public const string InvalidDoctor = "Select an active doctor for this course.";
    public const string CourseHasEnrollments = "A course with active enrollments cannot be deactivated.";
    public const string DuplicateEmail = "An account with this email already exists.";
    public const string InvalidRequest = "The submitted request is invalid.";
    public const string DuplicateCode = "A course with this code already exists.";
    public const string DuplicateEnrollment = "This student is already enrolled in this course.";
    public const string EnrollmentHasAcademicRecords = "An enrollment with attendance or grades cannot be removed.";
    public const string DuplicateAttendance = "Attendance already recorded for this date.";
    public const string DuplicateGrade = "Grade already entered for this type.";
    public const string InvalidScore = "Score must be between 0 and 100.";
    public const string FutureAttendanceDate = "Attendance date cannot be in the future.";
    public const string InvalidAttendanceStatus = "Select a valid attendance status.";
    public const string Unauthorized = "You do not have permission to perform this action.";
    public const string UnauthorizedOwnership = "Unauthorized";
    public const string NotFound = "The requested resource was not found.";
}
