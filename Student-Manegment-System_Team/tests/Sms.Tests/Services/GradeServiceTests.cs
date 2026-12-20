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

public sealed class GradeServiceTests
{
    [Fact]
    public async Task EnterAsync_RejectsDuplicateEnrollmentAndGradeType()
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
        var service = new GradeService(dbContext, new FixedCurrentUserService(course.UserId));

        var result = await service.EnterAsync(
            course.CourseId,
            enrollment.EnrollmentId,
            GradeType.Midterm,
            85m);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.DuplicateGrade, result.Error);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public async Task EnterAsync_RejectsScoresOutsideZeroToOneHundred(decimal score)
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
        var service = new GradeService(dbContext, new FixedCurrentUserService(course.UserId));

        var result = await service.EnterAsync(
            course.CourseId,
            enrollment.EnrollmentId,
            GradeType.Final,
            score);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.InvalidScore, result.Error);
    }

    [Fact]
    public async Task GetByCourseAsync_EnforcesOwnership()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var courseId = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Code == "CS101")
            .Select(item => item.CourseId)
            .SingleAsync();
        var adminUserId = await dbContext.Users.AsNoTracking()
            .Where(user => user.Email == "admin@sms.local")
            .Select(user => user.Id)
            .SingleAsync();
        var service = new GradeService(dbContext, new FixedCurrentUserService(adminUserId));

        var result = await service.GetByCourseAsync(courseId, 1, 10);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.UnauthorizedOwnership, result.Error);
    }

    [Fact]
    public async Task UpdateAsync_RejectsGradeOwnedByAnotherDoctor()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var grade = await dbContext.Grades.AsNoTracking().SingleAsync();
        var adminUserId = await dbContext.Users.AsNoTracking()
            .Where(user => user.Email == "admin@sms.local")
            .Select(user => user.Id)
            .SingleAsync();
        var service = new GradeService(dbContext, new FixedCurrentUserService(adminUserId));

        var result = await service.UpdateAsync(grade.GradeId, 90m);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.UnauthorizedOwnership, result.Error);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public async Task UpdateAsync_RejectsScoresOutsideZeroToOneHundred(decimal score)
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var grade = await dbContext.Grades.AsNoTracking()
            .Select(item => new { item.GradeId, item.Enrollment.Course.Doctor.UserId })
            .SingleAsync();
        var service = new GradeService(dbContext, new FixedCurrentUserService(grade.UserId));

        var result = await service.UpdateAsync(grade.GradeId, score);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.InvalidScore, result.Error);
    }

    [Fact]
    public async Task EnterAsync_RejectsEnrollmentOutsideCourse()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var course = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Code == "CS102")
            .Select(item => new { item.CourseId, item.Doctor.UserId })
            .SingleAsync();
        var enrollment = await dbContext.Enrollments.AsNoTracking().SingleAsync();
        var service = new GradeService(dbContext, new FixedCurrentUserService(course.UserId));

        var result = await service.EnterAsync(
            course.CourseId,
            enrollment.EnrollmentId,
            GradeType.Final,
            85m);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.NotFound, result.Error);
    }

    private sealed class FixedCurrentUserService(string? userId) : ICurrentUserService
    {
        public string? UserId { get; } = userId;

        public string? Role => "Doctor";

        public bool IsInRole(string role) => role == "Doctor";
    }
}
