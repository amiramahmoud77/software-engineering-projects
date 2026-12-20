using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Sms.Tests.Integration;

namespace Sms.Tests.Controllers;

public sealed class StudentControllerTests
{
    [Fact]
    public async Task Admin_CanSearchAndCreateStudentOverHttp()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var login = await LoginAsync(client, "admin@sms.local", "Admin@123");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var index = await client.GetAsync("/Admin/Students?search=Seed&page=1&pageSize=10");
        var indexContent = await index.Content.ReadAsStringAsync();
        Assert.True(index.StatusCode == HttpStatusCode.OK, indexContent);
        Assert.Contains("Seed Student", indexContent);

        var createPage = await client.GetAsync("/Admin/Students/Create");
        Assert.Equal(HttpStatusCode.OK, createPage.StatusCode);
        var token = GetAntiforgeryToken(await createPage.Content.ReadAsStringAsync());
        var created = await client.PostAsync(
            "/Admin/Students/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FullName"] = "HTTP Created Student",
                ["Email"] = "http-created-student@sms.local",
                ["Phone"] = "01012345678",
                ["Password"] = "Valid@123",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var detailsPath = GetPath(created.Headers.Location!);
        var details = await client.GetAsync(detailsPath);
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        Assert.Contains("HTTP Created Student", await details.Content.ReadAsStringAsync());

        var studentId = detailsPath.Split('/')[3];
        var editPath = detailsPath.Replace("/Details", "/Edit", StringComparison.Ordinal);
        var editPage = await client.GetAsync(editPath);
        var editToken = GetAntiforgeryToken(await editPage.Content.ReadAsStringAsync());
        var updated = await client.PostAsync(
            editPath,
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["StudentId"] = studentId,
                ["FullName"] = "HTTP Updated Student",
                ["Email"] = "http-updated-student@sms.local",
                ["Phone"] = "01087654321",
                ["__RequestVerificationToken"] = editToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, updated.StatusCode);

        var updatedDetailsPath = GetPath(updated.Headers.Location!);
        var updatedDetails = await client.GetAsync(updatedDetailsPath);
        Assert.Contains("HTTP Updated Student", await updatedDetails.Content.ReadAsStringAsync());
        var deleteToken = GetAntiforgeryToken(await updatedDetails.Content.ReadAsStringAsync());
        var deleted = await client.PostAsync(
            $"/Admin/Students/{studentId}/Delete",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = deleteToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, deleted.StatusCode);
        var removedFromSearch = await client.GetAsync(
            "/Admin/Students?search=HTTP%20Updated%20Student&page=1&pageSize=10");
        Assert.Contains("No students found.", await removedFromSearch.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateStudent_InvalidPhone_ReturnsFriendlyValidationMessage()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(client, "admin@sms.local", "Admin@123");

        var createPage = await client.GetAsync("/Admin/Students/Create");
        var token = GetAntiforgeryToken(await createPage.Content.ReadAsStringAsync());
        var response = await client.PostAsync(
            "/Admin/Students/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FullName"] = "Invalid Phone Student",
                ["Email"] = "invalid-phone-student@sms.local",
                ["Phone"] = "not-a-phone",
                ["Password"] = "Valid@123",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Please enter a valid phone number.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task StudentEndpoints_AnonymousRedirectsAndNonAdminsReceive403()
    {
        using var factory = new SmsWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var anonymousResponse = await anonymousClient.GetAsync("/Admin/Students");
        Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);
        Assert.StartsWith("/Account/Login", GetPath(anonymousResponse.Headers.Location!));

        using var doctorClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(doctorClient, "doctor@sms.local", "Doctor@123");
        Assert.Equal(HttpStatusCode.Forbidden, (await doctorClient.GetAsync("/Admin/Students")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await doctorClient.GetAsync("/Admin/Students/Create")).StatusCode);

        using var studentClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await LoginAsync(studentClient, "student@sms.local", "Student@123");
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.GetAsync("/Admin/Students")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.GetAsync("/Admin/Students/Create")).StatusCode);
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
