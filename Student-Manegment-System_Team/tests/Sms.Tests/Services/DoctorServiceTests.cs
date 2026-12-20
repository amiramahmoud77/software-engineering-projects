using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sms.Tests.Integration;
using Sms.Web.Common;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Services.Admin;
using Sms.Web.ViewModels.Admin.Doctors;

namespace Sms.Tests.Services;

public sealed class DoctorServiceTests
{
    [Fact]
    public async Task CreateAsync_DuplicateEmail_ReturnsFailure()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDoctorService>();

        var result = await service.CreateAsync(new DoctorCreateVm
        {
            FullName = "Duplicate Doctor",
            Email = "admin@sms.local",
            Department = "Engineering",
            Password = "Valid@123"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.DuplicateEmail, result.Error);
    }

    [Fact]
    public async Task CreateAsync_MissingDepartment_ReturnsFailure()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDoctorService>();

        var result = await service.CreateAsync(new DoctorCreateVm
        {
            FullName = "Department Missing",
            Email = "department-missing@sms.local",
            Department = " ",
            Password = "Valid@123"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidationMessages.Required, result.Error);
    }

    [Fact]
    public async Task DoctorCrud_CreatesUpdatesSoftDeletesAndBlocksSignIn()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var service = services.GetRequiredService<IDoctorService>();

        var createResult = await service.CreateAsync(new DoctorCreateVm
        {
            FullName = "New Doctor",
            Email = "new-doctor@sms.local",
            Department = "Mathematics",
            Password = "Valid@123"
        });
        Assert.True(createResult.IsSuccess, createResult.Error);

        var updateResult = await service.UpdateAsync(
            createResult.Value!.DoctorId,
            new DoctorEditVm
            {
                DoctorId = createResult.Value.DoctorId,
                FullName = "Updated Doctor",
                Email = "updated-doctor@sms.local",
                Department = "Physics"
            });
        var details = await service.GetByIdAsync(createResult.Value.DoctorId);

        Assert.True(updateResult.IsSuccess, updateResult.Error);
        Assert.True(details.IsSuccess, details.Error);
        Assert.Equal("Updated Doctor", details.Value!.FullName);
        Assert.Equal("Physics", details.Value.Department);

        var deleteResult = await service.SoftDeleteAsync(createResult.Value.DoctorId);

        Assert.True(deleteResult.IsSuccess, deleteResult.Error);
        var dbContext = services.GetRequiredService<AppDbContext>();
        var deletedDoctor = await dbContext.Doctors.IgnoreQueryFilters()
            .AsNoTracking()
            .Include(doctor => doctor.User)
            .SingleAsync(doctor => doctor.DoctorId == createResult.Value.DoctorId);
        Assert.True(deletedDoctor.IsDeleted);
        Assert.True(deletedDoctor.User.IsDeleted);

        var signInManager = services.GetRequiredService<SignInManager<ApplicationUser>>();
        var signInResult = await signInManager.CheckPasswordSignInAsync(
            deletedDoctor.User,
            "Valid@123",
            lockoutOnFailure: false);
        Assert.False(signInResult.Succeeded);
    }

    [Fact]
    public async Task GetAllForDropdownAsync_ExcludesSoftDeletedDoctors()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var service = services.GetRequiredService<IDoctorService>();
        var createResult = await service.CreateAsync(new DoctorCreateVm
        {
            FullName = "Dropdown Doctor",
            Email = "dropdown-doctor@sms.local",
            Department = "Chemistry",
            Password = "Valid@123"
        });
        Assert.True(createResult.IsSuccess, createResult.Error);
        await service.SoftDeleteAsync(createResult.Value!.DoctorId);

        var dropdown = await service.GetAllForDropdownAsync();

        Assert.True(dropdown.IsSuccess, dropdown.Error);
        Assert.DoesNotContain(dropdown.Value!, doctor => doctor.DoctorId == createResult.Value.DoctorId);
    }

    [Fact]
    public async Task GetAllAsync_SearchAndPagination_ReturnsMatchingPages()
    {
        using var factory = new SmsWebApplicationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/Account/Login");
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDoctorService>();

        for (var index = 0; index < 12; index++)
        {
            var createResult = await service.CreateAsync(new DoctorCreateVm
            {
                FullName = $"Paging Doctor {index:D2}",
                Email = $"paging-doctor-{index:D2}@sms.local",
                Department = "Research",
                Password = "Valid@123"
            });
            Assert.True(createResult.IsSuccess, createResult.Error);
        }

        var firstPage = await service.GetAllAsync("Paging Doctor", 1, 10);
        var secondPage = await service.GetAllAsync("Paging Doctor", 2, 10);

        Assert.True(firstPage.IsSuccess, firstPage.Error);
        Assert.True(secondPage.IsSuccess, secondPage.Error);
        Assert.Equal(12, firstPage.Value!.TotalCount);
        Assert.Equal(10, firstPage.Value.Items.Count);
        Assert.Equal(2, secondPage.Value!.Items.Count);
    }
}
