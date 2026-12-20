using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Models;

namespace Sms.Tests.Controllers;

public sealed class AccountAuthorizationTests
{
    [Fact]
    public async Task AdminLogin_AdminAccessAndLogout_WorkOverHttp()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginPage = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, loginPage.StatusCode);

        var login = await PostFormAsync(client, "/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = "admin@sms.local",
            ["Password"] = "Admin@123",
            ["RememberMe"] = "false"
        });

        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/", new Uri(new Uri("http://localhost"), login.Headers.Location!).AbsolutePath);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Admin/Students")).StatusCode);

        var logout = await PostFormAsync(client, "/Account/Logout", new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);

        var protectedPage = await client.GetAsync("/Admin/Students");
        Assert.Equal(HttpStatusCode.Redirect, protectedPage.StatusCode);
        Assert.StartsWith("/Account/Login", protectedPage.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task DoctorAccessingAdminOnlyPage_ReturnsForbidden()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        await client.GetAsync("/Account/Login");
        await CreateDoctorAsync(factory.Services);

        var login = await PostFormAsync(client, "/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = "integration-doctor@sms.local",
            ["Password"] = "Doctor@123",
            ["RememberMe"] = "false"
        });
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var response = await client.GetAsync("/Admin/Students");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task InvalidCredentials_ReturnLoginPageWithFriendlyError()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await PostFormAsync(client, "/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = "admin@sms.local",
            ["Password"] = "Incorrect@123",
            ["RememberMe"] = "false"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Invalid login attempt.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task IdentityConfiguration_UsesRequiredPasswordLockoutAndCookiePolicies()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");

        using var scope = factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IOptions<IdentityOptions>>().Value;
        var cookie = scope.ServiceProvider
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);

        Assert.Equal(8, identity.Password.RequiredLength);
        Assert.True(identity.Password.RequireDigit);
        Assert.True(identity.Password.RequireLowercase);
        Assert.True(identity.Password.RequireUppercase);
        Assert.True(identity.Password.RequireNonAlphanumeric);
        Assert.Equal(5, identity.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(5), identity.Lockout.DefaultLockoutTimeSpan);
        Assert.True(identity.Lockout.AllowedForNewUsers);
        Assert.True(identity.User.RequireUniqueEmail);
        Assert.False(identity.SignIn.RequireConfirmedAccount);

        Assert.True(cookie.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.SameAsRequest, cookie.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Lax, cookie.Cookie.SameSite);
        Assert.Equal(TimeSpan.FromHours(8), cookie.ExpireTimeSpan);
        Assert.True(cookie.SlidingExpiration);
        Assert.Equal("/Account/Login", cookie.LoginPath);
        Assert.Equal("/Account/AccessDenied", cookie.AccessDeniedPath);
    }

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string path,
        Dictionary<string, string> values)
    {
        var page = await client.GetAsync("/Account/Login");
        var html = await page.Content.ReadAsStringAsync();
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success, "The login page must include an antiforgery token.");
        values["__RequestVerificationToken"] = token.Groups[1].Value;

        return await client.PostAsync(path, new FormUrlEncodedContent(values));
    }

    private static async Task CreateDoctorAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = "integration-doctor@sms.local",
            Email = "integration-doctor@sms.local",
            FullName = "Integration Doctor"
        };
        var createResult = await userManager.CreateAsync(user, "Doctor@123");
        Assert.True(createResult.Succeeded, string.Join("; ", createResult.Errors.Select(error => error.Description)));

        var roleResult = await userManager.AddToRoleAsync(user, "Doctor");
        Assert.True(roleResult.Succeeded, string.Join("; ", roleResult.Errors.Select(error => error.Description)));
    }
}
