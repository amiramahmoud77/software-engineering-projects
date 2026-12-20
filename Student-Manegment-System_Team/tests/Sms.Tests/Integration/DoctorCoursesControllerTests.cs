using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Data;
using Sms.Web.Models;

namespace Sms.Tests.Controllers;

public sealed class DoctorCoursesControllerTests
{
    [Fact]
    public async Task Doctor_SeesAssignedCoursesAndGets403ForAnotherDoctorsCourse()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(client, "doctor@sms.local", "Doctor@123");
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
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
            Code = "OTHER10",
            Title = "Other doctor's course",
            CreditHours = 3,
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.Courses.Add(otherCourse);
        await dbContext.SaveChangesAsync();

        var assignedCourses = await client.GetAsync("/Doctor/DoctorCourses?search=CS101&page=1&pageSize=10");
        var assignedHtml = await assignedCourses.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, assignedCourses.StatusCode);
        Assert.Contains("Introduction to Programming", assignedHtml);
        Assert.DoesNotContain("Other doctor's course", assignedHtml);

        var ownedCourseId = await dbContext.Courses.AsNoTracking()
            .Where(course => course.Code == "CS101")
            .Select(course => course.CourseId)
            .SingleAsync();
        var enrolledStudents = await client.GetAsync(
            $"/Doctor/DoctorCourses/{ownedCourseId}/Students");
        Assert.Equal(HttpStatusCode.OK, enrolledStudents.StatusCode);
        Assert.Contains("Seed Student", await enrolledStudents.Content.ReadAsStringAsync());

        var wrongCourse = await client.GetAsync(
            $"/Doctor/DoctorCourses/{otherCourse.CourseId}/Students");
        Assert.Equal(HttpStatusCode.Forbidden, wrongCourse.StatusCode);
    }

    [Fact]
    public async Task DoctorCourses_AnonymousRedirectsAndAdminAndStudentReceive403()
    {
        using var factory = new SmsWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        Assert.Equal(HttpStatusCode.Redirect,
            (await anonymousClient.GetAsync("/Doctor/DoctorCourses")).StatusCode);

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
                (await client.GetAsync("/Doctor/DoctorCourses")).StatusCode);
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
}
