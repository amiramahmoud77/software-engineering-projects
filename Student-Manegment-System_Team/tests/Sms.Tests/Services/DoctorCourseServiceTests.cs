using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Services.Common;
using Sms.Web.Services.Doctors;
using Sms.Web.ViewModels.Doctor.Courses;

namespace Sms.Tests.Services;

public sealed class DoctorCourseServiceTests
{
    [Fact]
    public async Task GetAssignedCoursesAsync_ReturnsOnlyCoursesOwnedByCurrentDoctor()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var doctor = await dbContext.Doctors.AsNoTracking().SingleAsync();
        var adminUserId = await dbContext.Users.AsNoTracking()
            .Where(user => user.Email == "admin@sms.local")
            .Select(user => user.Id)
            .SingleAsync();
        var otherDoctor = new Doctor
        {
            UserId = adminUserId,
            Department = "Other department",
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.Doctors.Add(otherDoctor);
        await dbContext.SaveChangesAsync();
        dbContext.Courses.Add(new Course
        {
            DoctorId = otherDoctor.DoctorId,
            Code = "OTHER10",
            Title = "Other doctor's course",
            CreditHours = 3,
            CreatedAtUtc = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();

        var service = new DoctorCourseService(dbContext, new FixedCurrentUserService(doctor.UserId));
        var result = await service.GetAssignedCoursesAsync(1, 10);

        Assert.Equal(2, result.TotalCount);
        Assert.DoesNotContain(result.Items, course => course.Code == "OTHER10");
    }

    [Fact]
    public async Task GetCourseStudentsAsync_RejectsCourseOwnedByAnotherDoctor()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var doctor = await dbContext.Doctors.AsNoTracking().SingleAsync();
        var adminUserId = await dbContext.Users.AsNoTracking()
            .Where(user => user.Email == "admin@sms.local")
            .Select(user => user.Id)
            .SingleAsync();
        var otherDoctor = new Doctor
        {
            UserId = adminUserId,
            Department = "Other department",
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.Doctors.Add(otherDoctor);
        await dbContext.SaveChangesAsync();
        var course = new Course
        {
            DoctorId = otherDoctor.DoctorId,
            Code = "OTHER10",
            Title = "Other doctor's course",
            CreditHours = 3,
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync();

        var service = new DoctorCourseService(dbContext, new FixedCurrentUserService(doctor.UserId));
        var result = await service.GetCourseStudentsAsync(course.CourseId, 1, 10);

        Assert.False(result.IsSuccess);
        Assert.Equal("Unauthorized", result.Error);
    }

    [Fact]
    public async Task GetAssignedCoursesAsync_SearchAndPagination_ReturnsMatchingResults()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var doctor = await dbContext.Doctors.AsNoTracking().SingleAsync();
        for (var index = 0; index < 12; index++)
        {
            dbContext.Courses.Add(new Course
            {
                DoctorId = doctor.DoctorId,
                Code = $"P10{index:D3}",
                Title = $"Doctor course {index:D2}",
                CreditHours = 3,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        await dbContext.SaveChangesAsync();
        var service = new DoctorCourseService(dbContext, new FixedCurrentUserService(doctor.UserId));

        var firstPage = await service.GetAssignedCoursesAsync("P10", 1, 10);
        var secondPage = await service.GetAssignedCoursesAsync("P10", 2, 10);

        Assert.Equal(12, firstPage.TotalCount);
        Assert.Equal(10, firstPage.Items.Count);
        Assert.Equal(2, secondPage.Items.Count);
        Assert.All(firstPage.Items, course => Assert.StartsWith("P10", course.Code));
    }

    private sealed class FixedCurrentUserService(string? userId) : ICurrentUserService
    {
        public string? UserId { get; } = userId;

        public string? Role => "Doctor";

        public bool IsInRole(string role) => role == "Doctor";
    }
}
