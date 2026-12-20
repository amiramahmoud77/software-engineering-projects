using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Data;
using Sms.Web.Data.Seed;
using Sms.Web.Services.Common;

namespace Sms.Tests.Integration;

public sealed class SeederTests
{
    [Fact]
    public async Task Seeders_CreateExpectedDataAndRemainIdempotent()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");

        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var roles = services.GetRequiredService<RoleSeeder>();
        var users = services.GetRequiredService<UserSeeder>();
        var data = services.GetRequiredService<DataSeeder>();

        for (var run = 0; run < 2; run++)
        {
            await roles.SeedAsync();
            await users.SeedAsync();
            await data.SeedAsync();
        }

        var database = services.GetRequiredService<AppDbContext>();
        Assert.Equal(3, await database.Roles.AsNoTracking().CountAsync());
        Assert.Equal(3, await database.Users.AsNoTracking().CountAsync());
        Assert.Equal(1, await database.Students.AsNoTracking().CountAsync());
        Assert.Equal(1, await database.Doctors.AsNoTracking().CountAsync());
        Assert.Equal(2, await database.Courses.AsNoTracking().CountAsync());
        Assert.Equal(1, await database.Enrollments.AsNoTracking().CountAsync());
        Assert.Equal(1, await database.Attendances.AsNoTracking().CountAsync());
        Assert.Equal(1, await database.Grades.AsNoTracking().CountAsync());
        Assert.IsAssignableFrom<ICurrentUserService>(
            services.GetRequiredService<ICurrentUserService>());
    }

    [Theory]
    [InlineData("admin@sms.local", "Admin@123")]
    [InlineData("doctor@sms.local", "Doctor@123")]
    [InlineData("student@sms.local", "Student@123")]
    public async Task SeededAccount_CanSignInOverHttp(string email, string password)
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await PostLoginAsync(client, email, password);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", new Uri(new Uri("http://localhost"), response.Headers.Location!).AbsolutePath);
    }

    private static async Task<HttpResponseMessage> PostLoginAsync(
        HttpClient client,
        string email,
        string password)
    {
        var page = await client.GetAsync("/Account/Login");
        var html = await page.Content.ReadAsStringAsync();
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success, "The login page must include an antiforgery token.");

        return await client.PostAsync(
            "/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Password"] = password,
                ["RememberMe"] = "false",
                ["__RequestVerificationToken"] = token.Groups[1].Value
            }));
    }
}
