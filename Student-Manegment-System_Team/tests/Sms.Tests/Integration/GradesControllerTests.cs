using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Models.Enums;
using Sms.Web.Services.Admin;

namespace Sms.Tests.Controllers;

public sealed class GradesControllerTests
{
    [Fact]
    public async Task Doctor_CanEnterUpdateAndGetsFriendlyDuplicateAndScoreErrors()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var login = await LoginAsync(client, "doctor@sms.local", "Doctor@123");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<AppDbContext>();
        var studentId = await dbContext.Students.AsNoTracking()
            .Select(student => student.StudentId)
            .SingleAsync();
        var course = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Code == "CS102")
            .Select(item => new { item.CourseId, item.Code })
            .SingleAsync();
        var enrollmentResult = await services.GetRequiredService<IEnrollmentService>()
            .CreateAsync(studentId, course.CourseId);
        Assert.True(enrollmentResult.IsSuccess, enrollmentResult.Error);
        var enrollmentId = enrollmentResult.Value!.EnrollmentId;
        var pageUrl = $"/Doctor/Grades?courseId={course.CourseId}";
        var gradePage = await client.GetAsync(pageUrl);
        var gradeHtml = await gradePage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, gradePage.StatusCode);
        Assert.Contains("Seed Student", gradeHtml);
        var token = GetAntiforgeryToken(gradeHtml);
        var gradeForm = new Dictionary<string, string>
        {
            ["NewGrade.CourseId"] = course.CourseId.ToString(CultureInfo.InvariantCulture),
            ["NewGrade.EnrollmentId"] = enrollmentId.ToString(CultureInfo.InvariantCulture),
            ["NewGrade.GradeType"] = ((int)GradeType.Midterm).ToString(CultureInfo.InvariantCulture),
            ["NewGrade.Score"] = "85.00",
            ["__RequestVerificationToken"] = token
        };

        var entered = await client.PostAsync(
            "/Doctor/Grades/Enter",
            new FormUrlEncodedContent(gradeForm));
        Assert.Equal(HttpStatusCode.Redirect, entered.StatusCode);
        var grade = await dbContext.Grades.IgnoreQueryFilters()
            .SingleAsync(item =>
                item.EnrollmentId == enrollmentId &&
                item.GradeType == GradeType.Midterm);
        Assert.Equal(85m, grade.Score);

        var duplicate = await client.PostAsync(
            "/Doctor/Grades/Enter",
            new FormUrlEncodedContent(gradeForm));
        Assert.Equal(HttpStatusCode.Redirect, duplicate.StatusCode);
        var duplicatePage = await client.GetAsync(GetPath(duplicate.Headers.Location!));
        Assert.Contains("Grade already entered for this type.",
            await duplicatePage.Content.ReadAsStringAsync());

        var currentPage = await client.GetAsync(pageUrl);
        token = GetAntiforgeryToken(await currentPage.Content.ReadAsStringAsync());
        var updated = await client.PostAsync(
            $"/Doctor/Grades/{grade.GradeId}/Update",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["CourseId"] = course.CourseId.ToString(CultureInfo.InvariantCulture),
                ["Score"] = "90.50",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, updated.StatusCode);
        var updatedScore = await dbContext.Grades.IgnoreQueryFilters().AsNoTracking()
            .Where(item => item.GradeId == grade.GradeId)
            .Select(item => item.Score)
            .SingleAsync();
        Assert.Equal(90.50m, updatedScore);

        var invalidScore = await client.PostAsync(
            "/Doctor/Grades/Enter",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["NewGrade.CourseId"] = course.CourseId.ToString(CultureInfo.InvariantCulture),
                ["NewGrade.EnrollmentId"] = enrollmentId.ToString(CultureInfo.InvariantCulture),
                ["NewGrade.GradeType"] = ((int)GradeType.Final).ToString(CultureInfo.InvariantCulture),
                ["NewGrade.Score"] = "101",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, invalidScore.StatusCode);
        var invalidPage = await client.GetAsync(GetPath(invalidScore.Headers.Location!));
        Assert.Contains("Score must be between 0 and 100.",
            await invalidPage.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Doctor_CanSearchAndPaginateGrades()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(client, "doctor@sms.local", "Doctor@123");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var course = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Code == "CS101")
            .Select(item => new { item.CourseId })
            .SingleAsync();
        var enrollmentId = await dbContext.Enrollments.AsNoTracking()
            .Select(enrollment => enrollment.EnrollmentId)
            .SingleAsync();
        foreach (var type in new[] { GradeType.Final, GradeType.Practical, GradeType.Quiz })
        {
            dbContext.Grades.Add(new Grade
            {
                EnrollmentId = enrollmentId,
                GradeType = type,
                Score = 80m
            });
        }
        await dbContext.SaveChangesAsync();

        var response = await client.GetAsync(
            $"/Doctor/Grades?courseId={course.CourseId}&search={Uri.EscapeDataString("Seed Student")}&page=2&pageSize=2");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Page 2 of 2", html);
        Assert.Contains("Showing 2 of 4 grades.", html);
    }

    [Fact]
    public async Task GradeEndpoints_AnonymousRedirectsAndAdminAndStudentReceive403()
    {
        using var factory = new SmsWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        Assert.Equal(HttpStatusCode.Redirect,
            (await anonymousClient.GetAsync("/Doctor/Grades")).StatusCode);

        foreach (var (email, password) in new[]
                 {
                     ("admin@sms.local", "Admin@123"),
                     ("student@sms.local", "Student@123")
                 })
        {
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
            await LoginAsync(client, email, password);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.GetAsync("/Doctor/Grades")).StatusCode);
        }
    }

    private static async Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password)
    {
        var page = await client.GetAsync("/Account/Login");
        var token = GetAntiforgeryToken(await page.Content.ReadAsStringAsync());
        return await client.PostAsync(
            "/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Password"] = password,
                ["RememberMe"] = "false",
                ["__RequestVerificationToken"] = token
            }));
    }

    private static string GetAntiforgeryToken(string html)
    {
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success, "The form must include an antiforgery token.");
        return token.Groups[1].Value;
    }

    private static string GetPath(Uri location)
    {
        return new Uri(new Uri("http://localhost"), location).AbsolutePath;
    }
}
