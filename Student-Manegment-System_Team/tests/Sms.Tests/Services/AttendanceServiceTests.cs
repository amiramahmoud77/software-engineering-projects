using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Common;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Models.Enums;
using Sms.Web.Services.Common;
using Sms.Web.Services.Doctors;

namespace Sms.Tests.Services;

public sealed class AttendanceServiceTests
{
    [Fact]
    public async Task RecordAsync_RejectsDuplicateEnrollmentDate()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var course = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Code == "CS101")
            .Select(item => new { item.CourseId, item.Doctor.UserId })
            .SingleAsync();
        var enrollment = await dbContext.Enrollments.AsNoTracking().SingleAsync();
        var service = new AttendanceService(
            dbContext,
            new FixedCurrentUserService(course.UserId));

        var result = await service.RecordAsync(
            course.CourseId,
            enrollment.EnrollmentId,
            DateTime.UtcNow.Date,
            AttendanceStatus.Present);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.DuplicateAttendance, result.Error);
    }

    [Fact]
    public async Task RecordAsync_RejectsFutureDate()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var course = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Code == "CS101")
            .Select(item => new { item.CourseId, item.Doctor.UserId })
            .SingleAsync();
        var enrollment = await dbContext.Enrollments.AsNoTracking().SingleAsync();
        var service = new AttendanceService(
            dbContext,
            new FixedCurrentUserService(course.UserId));

        var result = await service.RecordAsync(
            course.CourseId,
            enrollment.EnrollmentId,
            DateTime.UtcNow.Date.AddDays(1),
            AttendanceStatus.Present);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.FutureAttendanceDate, result.Error);
    }

    [Fact]
    public async Task RecordAsync_RejectsCourseOwnedByAnotherDoctor()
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
        var otherCourse = new Course
        {
            DoctorId = otherDoctor.DoctorId,
            Code = "OTHER11",
            Title = "Other doctor's course",
            CreditHours = 3,
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.Courses.Add(otherCourse);
        await dbContext.SaveChangesAsync();
        var enrollment = await dbContext.Enrollments.AsNoTracking().SingleAsync();
        var service = new AttendanceService(
            dbContext,
            new FixedCurrentUserService(doctor.UserId));

        var result = await service.RecordAsync(
            otherCourse.CourseId,
            enrollment.EnrollmentId,
            DateTime.UtcNow.Date.AddDays(-1),
            AttendanceStatus.Present);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.UnauthorizedOwnership, result.Error);
    }

    [Fact]
    public async Task UpdateAsync_RejectsAttendanceOwnedByAnotherDoctor()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var adminUserId = await dbContext.Users.AsNoTracking()
            .Where(user => user.Email == "admin@sms.local")
            .Select(user => user.Id)
            .SingleAsync();
        dbContext.Doctors.Add(new Doctor
        {
            UserId = adminUserId,
            Department = "Other department",
            CreatedAtUtc = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();
        var attendance = await dbContext.Attendances.AsNoTracking().SingleAsync();
        var service = new AttendanceService(
            dbContext,
            new FixedCurrentUserService(adminUserId));

        var result = await service.UpdateAsync(attendance.AttendanceId, AttendanceStatus.Absent);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.UnauthorizedOwnership, result.Error);
    }

    [Fact]
    public async Task GetByCourseAsync_SearchPaginationAndScoreAreComputedFromRecords()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var course = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Code == "CS101")
            .Select(item => new { item.CourseId, item.Doctor.UserId })
            .SingleAsync();
        var enrollment = await dbContext.Enrollments.AsNoTracking().SingleAsync();
        var service = new AttendanceService(
            dbContext,
            new FixedCurrentUserService(course.UserId));

        for (var index = 0; index < 11; index++)
        {
            var result = await service.RecordAsync(
                course.CourseId,
                enrollment.EnrollmentId,
                DateTime.UtcNow.Date.AddDays(-index - 1),
                index % 2 == 0 ? AttendanceStatus.Present : AttendanceStatus.Absent);
            Assert.True(result.IsSuccess, result.Error);
        }

        var firstPage = await service.GetByCourseAsync(course.CourseId, "Seed Student", 1, 10);
        var secondPage = await service.GetByCourseAsync(course.CourseId, "Seed Student", 2, 10);

        Assert.True(firstPage.IsSuccess, firstPage.Error);
        Assert.True(secondPage.IsSuccess, secondPage.Error);
        Assert.Equal(12, firstPage.Value!.TotalCount);
        Assert.Equal(10, firstPage.Value.Items.Count);
        Assert.Equal(2, secondPage.Value!.Items.Count);
        Assert.Equal(58.33m, firstPage.Value.Items[0].AttendanceScore);
    }

    private sealed class FixedCurrentUserService(string? userId) : ICurrentUserService
    {
        public string? UserId { get; } = userId;

        public string? Role => "Doctor";

        public bool IsInRole(string role) => role == "Doctor";
    }
}
