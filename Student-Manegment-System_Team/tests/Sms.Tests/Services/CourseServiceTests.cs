using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Common;
using Sms.Web.Data;
using Sms.Web.Services.Admin;
using Sms.Web.ViewModels.Admin.Courses;

namespace Sms.Tests.Services;

public sealed class CourseServiceTests
{
    [Fact]
    public async Task CreateAsync_DuplicateCode_ReturnsFailureCaseInsensitively()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var courseService = services.GetRequiredService<ICourseService>();
        var doctorId = await services.GetRequiredService<AppDbContext>().Doctors
            .AsNoTracking()
            .Select(doctor => doctor.DoctorId)
            .FirstAsync();

        var result = await courseService.CreateAsync(new CourseCreateVm
        {
            Code = "cs101",
            Title = "Duplicate Course",
            CreditHours = 3,
            DoctorId = doctorId
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.DuplicateCode, result.Error);
    }

    [Fact]
    public async Task CreateAsync_RejectsCodeUsedBySoftDeletedCourse()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var service = services.GetRequiredService<ICourseService>();
        var doctorId = await services.GetRequiredService<AppDbContext>().Doctors
            .AsNoTracking()
            .Select(doctor => doctor.DoctorId)
            .FirstAsync();
        var original = await service.CreateAsync(new CourseCreateVm
        {
            Code = "RETIRED1",
            Title = "Retired course",
            CreditHours = 2,
            DoctorId = doctorId
        });
        Assert.True(original.IsSuccess, original.Error);
        var deleteResult = await service.SoftDeleteAsync(original.Value!.CourseId);
        Assert.True(deleteResult.IsSuccess, deleteResult.Error);

        var duplicate = await service.CreateAsync(new CourseCreateVm
        {
            Code = "RETIRED1",
            Title = "Replacement course",
            CreditHours = 2,
            DoctorId = doctorId
        });

        Assert.False(duplicate.IsSuccess);
        Assert.Equal(ValidationMessages.DuplicateCode, duplicate.Error);
    }

    [Fact]
    public async Task CreateAsync_InvalidCreditHours_ReturnsFailure()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var service = services.GetRequiredService<ICourseService>();
        var doctorId = await services.GetRequiredService<AppDbContext>().Doctors
            .AsNoTracking()
            .Select(doctor => doctor.DoctorId)
            .FirstAsync();

        var result = await service.CreateAsync(new CourseCreateVm
        {
            Code = "INVALID",
            Title = "Invalid Credit Course",
            CreditHours = 0,
            DoctorId = doctorId
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.InvalidCreditHours, result.Error);
    }

    [Fact]
    public async Task SoftDeleteAsync_BlocksCoursesWithActiveEnrollments()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<AppDbContext>();
        var seededCourseId = await dbContext.Courses.AsNoTracking()
            .Where(course => course.Code == "CS101")
            .Select(course => course.CourseId)
            .SingleAsync();
        var service = services.GetRequiredService<ICourseService>();

        var result = await service.SoftDeleteAsync(seededCourseId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.CourseHasEnrollments, result.Error);
    }

    [Fact]
    public async Task SoftDeleteAsync_BlocksCoursesWithEnrollmentsWhenStudentIsSoftDeleted()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var student = await dbContext.Students.SingleAsync();
        student.IsDeleted = true;
        await dbContext.SaveChangesAsync();
        var courseId = await dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
            .Where(course => course.Code == "CS101")
            .Select(course => course.CourseId)
            .SingleAsync();
        var service = scope.ServiceProvider.GetRequiredService<ICourseService>();

        var result = await service.SoftDeleteAsync(courseId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.CourseHasEnrollments, result.Error);
    }

    [Fact]
    public async Task ActiveCourses_RemainVisibleWhenAssignedDoctorIsSoftDeleted()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<AppDbContext>();
        var doctorId = await dbContext.Doctors.AsNoTracking()
            .Select(doctor => doctor.DoctorId)
            .SingleAsync();
        var courseId = await dbContext.Courses.AsNoTracking()
            .Where(course => course.Code == "CS101")
            .Select(course => course.CourseId)
            .SingleAsync();
        var doctorService = services.GetRequiredService<IDoctorService>();
        var courseService = services.GetRequiredService<ICourseService>();
        var deleteDoctor = await doctorService.SoftDeleteAsync(doctorId);
        Assert.True(deleteDoctor.IsSuccess, deleteDoctor.Error);

        var course = await courseService.GetByIdAsync(courseId);
        var courses = await courseService.GetAllAsync("CS101", 1, 10);

        Assert.True(course.IsSuccess, course.Error);
        Assert.Equal("Seed Doctor", course.Value!.DoctorName);
        Assert.True(courses.IsSuccess, courses.Error);
        Assert.Equal(1, courses.Value!.TotalCount);
    }

    [Fact]
    public async Task CourseCrud_CreateUpdateAndSoftDeleteWithoutEnrollments()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var service = services.GetRequiredService<ICourseService>();
        var doctorId = await services.GetRequiredService<AppDbContext>().Doctors
            .AsNoTracking()
            .Select(doctor => doctor.DoctorId)
            .FirstAsync();

        var createResult = await service.CreateAsync(new CourseCreateVm
        {
            Code = "ZZ101",
            Title = "Course Before Update",
            CreditHours = 4,
            DoctorId = doctorId
        });
        Assert.True(createResult.IsSuccess, createResult.Error);

        var updateResult = await service.UpdateAsync(
            createResult.Value!.CourseId,
            new CourseEditVm
            {
                CourseId = createResult.Value.CourseId,
                Code = "ZZ102",
                Title = "Course After Update",
                CreditHours = 5,
                DoctorId = doctorId
            });
        var details = await service.GetByIdAsync(createResult.Value.CourseId);

        Assert.True(updateResult.IsSuccess, updateResult.Error);
        Assert.True(details.IsSuccess, details.Error);
        Assert.Equal("ZZ102", details.Value!.Code);
        Assert.Equal("Course After Update", details.Value.Title);
        Assert.Equal(5, details.Value.CreditHours);

        var deleteResult = await service.SoftDeleteAsync(createResult.Value.CourseId);

        Assert.True(deleteResult.IsSuccess, deleteResult.Error);
        Assert.False((await service.GetByIdAsync(createResult.Value.CourseId)).IsSuccess);
    }

    [Fact]
    public async Task GetAllAsync_SearchAndPagination_ReturnsMatchingPages()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var service = services.GetRequiredService<ICourseService>();
        var doctorId = await services.GetRequiredService<AppDbContext>().Doctors
            .AsNoTracking()
            .Select(doctor => doctor.DoctorId)
            .FirstAsync();

        for (var index = 0; index < 12; index++)
        {
            var result = await service.CreateAsync(new CourseCreateVm
            {
                Code = $"PAGE{index:D2}",
                Title = $"Pagination Course {index:D2}",
                CreditHours = 3,
                DoctorId = doctorId
            });
            Assert.True(result.IsSuccess, result.Error);
        }

        var firstPage = await service.GetAllAsync("Pagination Course", 1, 10);
        var secondPage = await service.GetAllAsync("Pagination Course", 2, 10);

        Assert.True(firstPage.IsSuccess, firstPage.Error);
        Assert.True(secondPage.IsSuccess, secondPage.Error);
        Assert.Equal(12, firstPage.Value!.TotalCount);
        Assert.Equal(10, firstPage.Value.Items.Count);
        Assert.Equal(2, secondPage.Value!.Items.Count);
    }
}
