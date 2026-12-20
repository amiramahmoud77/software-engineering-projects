using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Data;

namespace Sms.Tests.Controllers;

public sealed class CourseControllerTests
{
    [Fact]
    public async Task Admin_CanSearchAndCreateCourseOverHttp()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var login = await LoginAsync(client, "admin@sms.local", "Admin@123");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var index = await client.GetAsync("/Admin/Courses?search=CS101&page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);
        Assert.Contains("Introduction to Programming", await index.Content.ReadAsStringAsync());

        var createPage = await client.GetAsync("/Admin/Courses/Create");
        var createHtml = await createPage.Content.ReadAsStringAsync();
        Assert.Contains("Seed Doctor", createHtml);
        var token = GetAntiforgeryToken(createHtml);
        using var scope = factory.Services.CreateScope();
        var doctorId = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Doctors
            .AsNoTracking()
            .Select(doctor => doctor.DoctorId)
            .FirstAsync();
        var created = await client.PostAsync(
            "/Admin/Courses/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Code"] = "HTTP101",
                ["Title"] = "HTTP Created Course",
                ["CreditHours"] = "3",
                ["DoctorId"] = doctorId.ToString(),
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var details = await client.GetAsync(GetPath(created.Headers.Location!));
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        Assert.Contains("HTTP Created Course", await details.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CourseEndpoints_AnonymousRedirectsAndNonAdminsReceive403()
    {
        using var factory = new SmsWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var anonymousResponse = await anonymousClient.GetAsync("/Admin/Courses");
        Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);

        using var doctorClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(doctorClient, "doctor@sms.local", "Doctor@123");
        Assert.Equal(HttpStatusCode.Forbidden, (await doctorClient.GetAsync("/Admin/Courses")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await doctorClient.GetAsync("/Admin/Courses/Create")).StatusCode);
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
