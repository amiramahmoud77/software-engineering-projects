namespace Sms.Web.Data.Seed;

/// <summary>
/// The demo data the seeder guarantees on every start. Kept in one place so the
/// account seeder and the data seeder can never drift apart.
/// </summary>
internal static class SeedData
{
    public const string AdminEmail = "admin@gmail.com";
    public const string AdminPassword = "Admin@123";
    public const string AdminName = "Reda Elsayed";

    public const string PrimaryDoctorEmail = "doctor@gmail.com";
    public const string DoctorPassword = "Doctor@123";

    public const string PrimaryStudentEmail = "student@gmail.com";
    public const string StudentPassword = "Student@123";

    public static readonly (string Email, string FullName, string Department)[] Doctors =
    [
        (PrimaryDoctorEmail, "Dr. Hany Saeed", "Computer Science"),
        ("mohamed.hassan@gmail.com", "Mohamed Hassan", "Software Engineering")
    ];

    /// <summary>The roster in display order: the primary demo student first.</summary>
    public static readonly (string Email, string FullName, string Phone)[] Students =
    [
        (PrimaryStudentEmail, "Reda El-Sayed El-Tabei", "01000000001"),
        ("khaled.elgohary@gmail.com", "Khaled Gamal Mohamed El-Gohary", "01000000002"),
        ("hazem.mamlouk@gmail.com", "Hazem Ashraf Mohamed Mamlouk", "01000000003"),
        ("mohamed.elmetwally@gmail.com", "Mohamed Attwa Attwa El-Metwally", "01000000004"),
        ("elshafei.elghareeb@gmail.com", "El-Shafei Mohamed El-Ghareeb Mahmoud", "01000000005"),
        ("mohamed.nemes@gmail.com", "Mohamed Awad Abdel-Aleem Nemes", "01000000006")
    ];

    /// <summary>The seeded courses, split between the two seeded doctors.</summary>
    public static readonly (string Code, string Title, string DoctorEmail)[] Courses =
    [
        ("CS201", "بناء الحاسب", PrimaryDoctorEmail),
        ("CS202", "تطوير تطبيقات الجوال", PrimaryDoctorEmail),
        ("CS203", "هندسة البرمجيات", "mohamed.hassan@gmail.com"),
        ("CS204", "تحليل الخوارزميات", "mohamed.hassan@gmail.com"),
        ("CS205", "ادارة البيانات الضخمة", "mohamed.hassan@gmail.com")
    ];

    /// <summary>
    /// Enrollments with the demo marks that go with them: midterm and final scores
    /// out of 100, then how many sessions the student attended and missed.
    /// </summary>
    public static readonly (string StudentEmail, string CourseCode, int Midterm, int Final, int Present, int Absent)[] EnrollmentPlan =
    [
        (PrimaryStudentEmail, "CS201", 72, 83, 9, 1),
        (PrimaryStudentEmail, "CS202", 69, 78, 8, 2),
        (PrimaryStudentEmail, "CS203", 67, 75, 9, 1),
        (PrimaryStudentEmail, "CS204", 64, 67, 7, 3),
        (PrimaryStudentEmail, "CS205", 70, 81, 10, 0),

        ("khaled.elgohary@gmail.com", "CS201", 70, 78, 8, 2),
        ("khaled.elgohary@gmail.com", "CS202", 73, 86, 10, 0),
        ("khaled.elgohary@gmail.com", "CS204", 66, 72, 7, 3),

        ("hazem.mamlouk@gmail.com", "CS201", 67, 69, 7, 3),
        ("hazem.mamlouk@gmail.com", "CS203", 71, 82, 9, 1),
        ("hazem.mamlouk@gmail.com", "CS205", 69, 77, 8, 2),

        ("mohamed.elmetwally@gmail.com", "CS202", 74, 91, 10, 0),
        ("mohamed.elmetwally@gmail.com", "CS203", 72, 84, 9, 1),
        ("mohamed.elmetwally@gmail.com", "CS204", 68, 75, 8, 2),

        ("elshafei.elghareeb@gmail.com", "CS201", 65, 66, 6, 4),
        ("elshafei.elghareeb@gmail.com", "CS205", 67, 71, 8, 2),

        ("mohamed.nemes@gmail.com", "CS202", 69, 79, 9, 1),
        ("mohamed.nemes@gmail.com", "CS203", 66, 68, 7, 3),
        ("mohamed.nemes@gmail.com", "CS204", 70, 80, 8, 2),
        ("mohamed.nemes@gmail.com", "CS205", 71, 83, 9, 1)
    ];

    /// <summary>Legacy demo courses from the first version of the seeder.</summary>
    public static readonly string[] RetiredCourseCodes = ["CS101", "CS102"];
}
