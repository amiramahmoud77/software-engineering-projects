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

public sealed class AttendanceControllerTests
{
    [Fact]
    public async Task Doctor_CanRecordUpdateAndGetsFriendlyDuplicateError()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(client, "doctor@sms.local", "Doctor@123");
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
        var pageUrl = $"/Doctor/Attendance?courseId={course.CourseId}";
        var attendancePage = await client.GetAsync(pageUrl);
        var attendanceHtml = await attendancePage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, attendancePage.StatusCode);
        Assert.Contains("Seed Student", attendanceHtml);
        var token = GetAntiforgeryToken(attendanceHtml);
        var attendanceDate = DateTime.UtcNow.Date.AddDays(-1);
        var form = new Dictionary<string, string>
        {
            ["NewAttendance.CourseId"] = course.CourseId.ToString(CultureInfo.InvariantCulture),
            ["NewAttendance.EnrollmentId"] = enrollmentId.ToString(CultureInfo.InvariantCulture),
            ["NewAttendance.DateUtc"] = attendanceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["NewAttendance.Status"] = ((int)AttendanceStatus.Absent).ToString(CultureInfo.InvariantCulture),
            ["__RequestVerificationToken"] = token
        };

        var recorded = await client.PostAsync(
            "/Doctor/Attendance/Record",
            new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.Redirect, recorded.StatusCode);
        var createdAttendance = await dbContext.Attendances.IgnoreQueryFilters()
            .SingleAsync(attendance =>
                attendance.EnrollmentId == enrollmentId &&
                attendance.DateUtc == DateTime.SpecifyKind(attendanceDate, DateTimeKind.Utc));

        var duplicate = await client.PostAsync(
            "/Doctor/Attendance/Record",
            new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.Redirect, duplicate.StatusCode);
        var duplicatePage = await client.GetAsync(GetPath(duplicate.Headers.Location!));
        Assert.Contains("Attendance already recorded for this date.",
            await duplicatePage.Content.ReadAsStringAsync());

        var updatePage = await client.GetAsync(pageUrl);
        token = GetAntiforgeryToken(await updatePage.Content.ReadAsStringAsync());
        var updated = await client.PostAsync(
            $"/Doctor/Attendance/{createdAttendance.AttendanceId}/Update",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["CourseId"] = course.CourseId.ToString(CultureInfo.InvariantCulture),
                ["Status"] = ((int)AttendanceStatus.Present).ToString(CultureInfo.InvariantCulture),
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, updated.StatusCode);
        var updatedStatus = await dbContext.Attendances.IgnoreQueryFilters().AsNoTracking()
            .Where(attendance => attendance.AttendanceId == createdAttendance.AttendanceId)
            .Select(attendance => attendance.Status)
            .SingleAsync();
        Assert.Equal(AttendanceStatus.Present, updatedStatus);
        Assert.Contains("100.00%",
            await (await client.GetAsync(GetPath(updated.Headers.Location!))).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AttendanceEndpoints_AnonymousRedirectsAndAdminAndStudentReceive403()
    {
        using var factory = new SmsWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        Assert.Equal(HttpStatusCode.Redirect,
            (await anonymousClient.GetAsync("/Doctor/Attendance")).StatusCode);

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
                (await client.GetAsync("/Doctor/Attendance")).StatusCode);
        }
    }

    [Fact]
    public async Task Doctor_CanSearchAndPaginateAttendanceRecords()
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
            .Select(item => item.CourseId)
            .SingleAsync();
        var enrollmentId = await dbContext.Enrollments.AsNoTracking()
            .Select(enrollment => enrollment.EnrollmentId)
            .SingleAsync();
        for (var index = 0; index < 11; index++)
        {
            dbContext.Attendances.Add(new Attendance
            {
                EnrollmentId = enrollmentId,
                DateUtc = DateTime.SpecifyKind(
                    DateTime.UtcNow.Date.AddDays(-index - 2),
                    DateTimeKind.Utc),
                Status = index % 2 == 0 ? AttendanceStatus.Present : AttendanceStatus.Absent
            });
        }

        await dbContext.SaveChangesAsync();

        var response = await client.GetAsync(
            $"/Doctor/Attendance?courseId={course}&search={Uri.EscapeDataString("Seed Student")}&page=2&pageSize=10");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Page 2 of 2", html);
        Assert.Contains("Showing 2 of 12 records.", html);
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
