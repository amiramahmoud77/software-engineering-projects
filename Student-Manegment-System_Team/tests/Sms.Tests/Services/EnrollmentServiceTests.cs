using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Common;
using Sms.Web.Data;
using Sms.Web.Services.Admin;
using Sms.Web.ViewModels.Admin.Courses;

namespace Sms.Tests.Services;

public sealed class EnrollmentServiceTests
{
    [Fact]
    public async Task CreateAsync_RejectsDuplicateStudentCoursePair()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var studentId = await dbContext.Students.AsNoTracking()
            .Select(student => student.StudentId)
            .SingleAsync();
        var courseId = await dbContext.Courses.AsNoTracking()
            .Where(course => course.Code == "CS101")
            .Select(course => course.CourseId)
            .SingleAsync();
        var service = scope.ServiceProvider.GetRequiredService<IEnrollmentService>();

        var result = await service.CreateAsync(studentId, courseId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.DuplicateEnrollment, result.Error);
    }

    [Fact]
    public async Task GetAllAsync_SearchAndPagination_ReturnsMatchingEnrollmentPages()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<AppDbContext>();
        var studentId = await dbContext.Students.AsNoTracking()
            .Select(student => student.StudentId)
            .SingleAsync();
        var doctorId = await dbContext.Doctors.AsNoTracking()
            .Select(doctor => doctor.DoctorId)
            .SingleAsync();
        var courseService = services.GetRequiredService<ICourseService>();
        var enrollmentService = services.GetRequiredService<IEnrollmentService>();

        for (var index = 0; index < 12; index++)
        {
            var course = await courseService.CreateAsync(new CourseCreateVm
            {
                Code = $"ENR{index:D3}",
                Title = $"Enrollment page {index:D2}",
                CreditHours = 3,
                DoctorId = doctorId
            });
            Assert.True(course.IsSuccess, course.Error);
            var enrollment = await enrollmentService.CreateAsync(studentId, course.Value!.CourseId);
            Assert.True(enrollment.IsSuccess, enrollment.Error);
        }

        var firstPage = await enrollmentService.GetAllAsync("ENR", 1, 10);
        var secondPage = await enrollmentService.GetAllAsync("ENR", 2, 10);

        Assert.True(firstPage.IsSuccess, firstPage.Error);
        Assert.True(secondPage.IsSuccess, secondPage.Error);
        Assert.Equal(12, firstPage.Value!.TotalCount);
        Assert.Equal(10, firstPage.Value.Items.Count);
        Assert.Equal(2, secondPage.Value!.Items.Count);
        Assert.All(firstPage.Value.Items, enrollment => Assert.StartsWith("ENR", enrollment.CourseCode));
    }

    [Fact]
    public async Task RemoveAsync_HardDeletesEnrollmentWithoutAcademicRecords()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<AppDbContext>();
        var studentId = await dbContext.Students.AsNoTracking()
            .Select(student => student.StudentId)
            .SingleAsync();
        var courseId = await dbContext.Courses.AsNoTracking()
            .Where(course => course.Code == "CS102")
            .Select(course => course.CourseId)
            .SingleAsync();
        var enrollmentService = services.GetRequiredService<IEnrollmentService>();
        var created = await enrollmentService.CreateAsync(studentId, courseId);
        Assert.True(created.IsSuccess, created.Error);
        var enrollmentId = created.Value!.EnrollmentId;

        var result = await enrollmentService.RemoveAsync(enrollmentId);

        Assert.True(result.IsSuccess, result.Error);
        Assert.False(await dbContext.Enrollments.IgnoreQueryFilters()
            .AnyAsync(enrollment => enrollment.EnrollmentId == enrollmentId));
    }

    [Fact]
    public async Task RemoveAsync_PreservesEnrollmentWithAttendanceOrGrades()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var enrollmentId = await dbContext.Enrollments.AsNoTracking()
            .Select(enrollment => enrollment.EnrollmentId)
            .SingleAsync();
        var service = scope.ServiceProvider.GetRequiredService<IEnrollmentService>();

        var result = await service.RemoveAsync(enrollmentId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.EnrollmentHasAcademicRecords, result.Error);
    }
}
