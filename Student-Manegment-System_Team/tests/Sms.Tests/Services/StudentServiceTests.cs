using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Common;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Services.Admin;
using Sms.Web.ViewModels.Admin.Students;

namespace Sms.Tests.Services;

public sealed class StudentServiceTests
{
    [Fact]
    public async Task CreateAsync_DuplicateEmail_ReturnsFailure()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IStudentService>();

        var result = await service.CreateAsync(new StudentCreateVm
        {
            FullName = "Duplicate Account",
            Email = "admin@sms.local",
            Phone = "01012345678",
            Password = "Valid@123"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.DuplicateEmail, result.Error);
    }

    [Fact]
    public async Task CreateAsync_InvalidPhone_ReturnsFailure()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IStudentService>();

        var result = await service.CreateAsync(new StudentCreateVm
        {
            FullName = "Invalid Phone",
            Email = "invalid-phone@sms.local",
            Phone = "not-a-phone",
            Password = "Valid@123"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.InvalidPhone, result.Error);
    }

    [Fact]
    public async Task CreateAsync_NullPhone_ReturnsFailureWithoutThrowing()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IStudentService>();

        var result = await service.CreateAsync(new StudentCreateVm
        {
            FullName = "Null Phone",
            Email = "null-phone@sms.local",
            Phone = null!,
            Password = "Valid@123"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.InvalidPhone, result.Error);
    }

    [Fact]
    public async Task CreateAsync_MissingPassword_ReturnsFailure()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IStudentService>();

        var result = await service.CreateAsync(new StudentCreateVm
        {
            FullName = "Missing Password",
            Email = "missing-password@sms.local",
            Phone = "01012345678",
            Password = string.Empty
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.Required, result.Error);
    }

    [Fact]
    public async Task GetAllAsync_SearchAndPagination_ReturnsMatchingPages()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IStudentService>();

        for (var index = 0; index < 12; index++)
        {
            var createResult = await service.CreateAsync(new StudentCreateVm
            {
                FullName = $"Search Student {index:D2}",
                Email = $"search-student-{index:D2}@sms.local",
                Phone = "01012345678",
                Password = "Valid@123"
            });
            Assert.True(createResult.IsSuccess, createResult.Error);
        }

        var firstPageResult = await service.GetAllAsync("Search Student", 1, 10);
        var secondPageResult = await service.GetAllAsync("Search Student", 2, 10);
        var beyondLastPageResult = await service.GetAllAsync("Search Student", 999, 10);

        Assert.True(firstPageResult.IsSuccess, firstPageResult.Error);
        Assert.True(secondPageResult.IsSuccess, secondPageResult.Error);
        Assert.True(beyondLastPageResult.IsSuccess, beyondLastPageResult.Error);
        Assert.Equal(12, firstPageResult.Value!.TotalCount);
        Assert.Equal(2, firstPageResult.Value.TotalPages);
        Assert.Equal(10, firstPageResult.Value.Items.Count);
        Assert.Equal(2, secondPageResult.Value!.Items.Count);
        Assert.Equal(2, beyondLastPageResult.Value!.PageNumber);
        Assert.Equal(2, beyondLastPageResult.Value.Items.Count);
    }

    [Fact]
    public async Task UpdateAsync_ChangesStudentAndAccountDetails()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IStudentService>();
        var createResult = await service.CreateAsync(new StudentCreateVm
        {
            FullName = "Before Update",
            Email = "before-update@sms.local",
            Phone = "01012345678",
            Password = "Valid@123"
        });
        Assert.True(createResult.IsSuccess, createResult.Error);

        var updateResult = await service.UpdateAsync(
            createResult.Value!.StudentId,
            new StudentEditVm
            {
                StudentId = createResult.Value.StudentId,
                FullName = "After Update",
                Email = "after-update@sms.local",
                Phone = "01087654321"
            });
        var detailsResult = await service.GetByIdAsync(createResult.Value.StudentId);

        Assert.True(updateResult.IsSuccess, updateResult.Error);
        Assert.True(detailsResult.IsSuccess, detailsResult.Error);
        Assert.Equal("After Update", detailsResult.Value!.FullName);
        Assert.Equal("after-update@sms.local", detailsResult.Value.Email);
        Assert.Equal("01087654321", detailsResult.Value.Phone);
    }

    [Fact]
    public async Task SoftDeleteAsync_MarksProfileAndUserDeletedAndBlocksSignIn()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var studentService = services.GetRequiredService<IStudentService>();
        var createResult = await studentService.CreateAsync(new StudentCreateVm
        {
            FullName = "Delete Candidate",
            Email = "delete-candidate@sms.local",
            Phone = "01012345678",
            Password = "Valid@123"
        });
        Assert.True(createResult.IsSuccess, createResult.Error);

        var deleteResult = await studentService.SoftDeleteAsync(createResult.Value!.StudentId);

        Assert.True(deleteResult.IsSuccess, deleteResult.Error);
        var dbContext = services.GetRequiredService<AppDbContext>();
        var deletedStudent = await dbContext.Students.IgnoreQueryFilters()
            .AsNoTracking()
            .Include(student => student.User)
            .SingleAsync(student => student.StudentId == createResult.Value.StudentId);
        Assert.True(deletedStudent.IsDeleted);
        Assert.True(deletedStudent.User.IsDeleted);

        var signInManager = services.GetRequiredService<SignInManager<ApplicationUser>>();
        var signInResult = await signInManager.CheckPasswordSignInAsync(
            deletedStudent.User,
            "Valid@123",
            lockoutOnFailure: false);
        Assert.False(signInResult.Succeeded);
    }
}
