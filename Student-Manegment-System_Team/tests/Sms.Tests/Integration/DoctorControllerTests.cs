using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Sms.Tests.Integration;

namespace Sms.Tests.Controllers;

public sealed class DoctorControllerTests
{
    [Fact]
    public async Task Admin_CanSearchAndCreateDoctorOverHttp()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var login = await LoginAsync(client, "admin@sms.local", "Admin@123");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var index = await client.GetAsync("/Admin/Doctors?search=Seed&page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);
        Assert.Contains("Seed Doctor", await index.Content.ReadAsStringAsync());

        var createPage = await client.GetAsync("/Admin/Doctors/Create");
        var token = GetAntiforgeryToken(await createPage.Content.ReadAsStringAsync());
        var created = await client.PostAsync(
            "/Admin/Doctors/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FullName"] = "HTTP Created Doctor",
                ["Email"] = "http-created-doctor@sms.local",
                ["Department"] = "Computer Engineering",
                ["Password"] = "Valid@123",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var details = await client.GetAsync(GetPath(created.Headers.Location!));
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        Assert.Contains("HTTP Created Doctor", await details.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateDoctor_InvalidDepartment_ReturnsFriendlyValidationMessage()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(client, "admin@sms.local", "Admin@123");

        var createPage = await client.GetAsync("/Admin/Doctors/Create");
        var token = GetAntiforgeryToken(await createPage.Content.ReadAsStringAsync());
        var response = await client.PostAsync(
            "/Admin/Doctors/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FullName"] = "Invalid Department Doctor",
                ["Email"] = "invalid-department@sms.local",
                ["Department"] = new string('A', 101),
                ["Password"] = "Valid@123",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Please enter a valid department.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DoctorEndpoints_AnonymousRedirectsAndStudentReceives403()
    {
        using var factory = new SmsWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var anonymousResponse = await anonymousClient.GetAsync("/Admin/Doctors");
        Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);

        using var studentClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(studentClient, "student@sms.local", "Student@123");
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.GetAsync("/Admin/Doctors")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.GetAsync("/Admin/Doctors/Create")).StatusCode);

        using var doctorClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(doctorClient, "doctor@sms.local", "Doctor@123");
        Assert.Equal(HttpStatusCode.Forbidden, (await doctorClient.GetAsync("/Admin/Doctors")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await doctorClient.GetAsync("/Admin/Doctors/Create")).StatusCode);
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
