using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Data;
using Sms.Web.Services.Admin;

namespace Sms.Tests.Controllers;

public sealed class EnrollmentControllerTests
{
    [Fact]
    public async Task Admin_CanEnrollStudentAndSeesFriendlyDuplicateError()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var login = await LoginAsync(client, "admin@sms.local", "Admin@123");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var createPage = await client.GetAsync("/Admin/Enrollments/Create");
        var createHtml = await createPage.Content.ReadAsStringAsync();
        Assert.Contains("Seed Student", createHtml);
        Assert.Contains("CS102 - Data Structures", createHtml);
        var token = GetAntiforgeryToken(createHtml);
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var studentId = await dbContext.Students.AsNoTracking()
            .Select(student => student.StudentId)
            .SingleAsync();
        var courseId = await dbContext.Courses.AsNoTracking()
            .Where(course => course.Code == "CS102")
            .Select(course => course.CourseId)
            .SingleAsync();
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["StudentId"] = studentId.ToString(),
            ["CourseId"] = courseId.ToString(),
            ["__RequestVerificationToken"] = token
        });

        var created = await client.PostAsync("/Admin/Enrollments/Create", form);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var index = await client.GetAsync(GetPath(created.Headers.Location!));
        var indexHtml = await index.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);
        Assert.Contains("Seed Student", indexHtml);
        Assert.Contains("CS102", indexHtml);

        var duplicate = await client.PostAsync(
            "/Admin/Enrollments/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["StudentId"] = studentId.ToString(),
                ["CourseId"] = courseId.ToString(),
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        Assert.Contains("This student is already enrolled in this course.",
            await duplicate.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task EnrollmentEndpoints_AnonymousRedirectsAndDoctorReceives403()
    {
        using var factory = new SmsWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        Assert.Equal(HttpStatusCode.Redirect,
            (await anonymousClient.GetAsync("/Admin/Enrollments")).StatusCode);

        using var doctorClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(doctorClient, "doctor@sms.local", "Doctor@123");
        Assert.Equal(HttpStatusCode.Forbidden,
            (await doctorClient.GetAsync("/Admin/Enrollments")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await doctorClient.GetAsync("/Admin/Enrollments/Create")).StatusCode);
    }

    [Fact]
    public async Task Admin_RemovePreservesAcademicRecordsAndDeletesUnreferencedEnrollment()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(client, "admin@sms.local", "Admin@123");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<AppDbContext>();
        var seededEnrollmentId = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.Course.Code == "CS101")
            .Select(enrollment => enrollment.EnrollmentId)
            .SingleAsync();
        var page = await client.GetAsync("/Admin/Enrollments");
        var token = GetAntiforgeryToken(await page.Content.ReadAsStringAsync());

        var restricted = await client.PostAsync(
            $"/Admin/Enrollments/{seededEnrollmentId}/Remove",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, restricted.StatusCode);
        var restrictedPage = await client.GetAsync(GetPath(restricted.Headers.Location!));
        Assert.Contains("An enrollment with attendance or grades cannot be removed.",
            await restrictedPage.Content.ReadAsStringAsync());

        var studentId = await dbContext.Students.AsNoTracking()
            .Select(student => student.StudentId)
            .SingleAsync();
        var courseId = await dbContext.Courses.AsNoTracking()
            .Where(course => course.Code == "CS102")
            .Select(course => course.CourseId)
            .SingleAsync();
        var created = await services.GetRequiredService<IEnrollmentService>()
            .CreateAsync(studentId, courseId);
        Assert.True(created.IsSuccess, created.Error);
        var freshPage = await client.GetAsync("/Admin/Enrollments");
        token = GetAntiforgeryToken(await freshPage.Content.ReadAsStringAsync());

        var removed = await client.PostAsync(
            $"/Admin/Enrollments/{created.Value!.EnrollmentId}/Remove",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
        var finalPage = await client.GetAsync(GetPath(removed.Headers.Location!));
        var finalHtml = await finalPage.Content.ReadAsStringAsync();
        Assert.Contains("Enrollment removed.", finalHtml);
        Assert.DoesNotContain("CS102", finalHtml);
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
