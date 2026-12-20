using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sms.Web.Data;
using Sms.Web.Models;

namespace Sms.Web.Data.Seed;

public sealed class UserSeeder(
    UserManager<ApplicationUser> userManager,
    AppDbContext dbContext)
{
    public async Task SeedAsync()
    {
        var admin = await EnsureUserAsync(
            "admin@sms.local",
            "System Administrator",
            "Admin@123",
            "Admin");
        var doctor = await EnsureUserAsync(
            "doctor@sms.local",
            "Seed Doctor",
            "Doctor@123",
            "Doctor");
        var student = await EnsureUserAsync(
            "student@sms.local",
            "Seed Student",
            "Student@123",
            "Student");

        if (!await dbContext.Doctors.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(profile => profile.UserId == doctor.Id))
        {
            dbContext.Doctors.Add(new Doctor
            {
                UserId = doctor.Id,
                Department = "Computer Science",
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        if (!await dbContext.Students.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(profile => profile.UserId == student.Id))
        {
            dbContext.Students.Add(new Student
            {
                UserId = student.Id,
                Phone = "01000000000",
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task<ApplicationUser> EnsureUserAsync(
        string email,
        string fullName,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                CreatedAtUtc = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(user, password);
            SeedResult.EnsureSucceeded(createResult, $"Could not create the '{email}' account.");
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            SeedResult.EnsureSucceeded(roleResult, $"Could not assign the '{role}' role to '{email}'.");
        }

        return user;
    }
}
