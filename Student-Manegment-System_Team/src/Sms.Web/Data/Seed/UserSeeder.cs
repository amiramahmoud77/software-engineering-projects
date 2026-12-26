using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sms.Web.Data;
using Sms.Web.Models;

namespace Sms.Web.Data.Seed;

public sealed class UserSeeder(
    UserManager<ApplicationUser> userManager,
    AppDbContext dbContext)
{
    private const string LegacyEmailSuffix = "@sms.local";

    public async Task SeedAsync()
    {
        await EnsureUserAsync(SeedData.AdminEmail, SeedData.AdminName, SeedData.AdminPassword, "Admin");

        var primaryDoctor = await EnsureUserAsync(
            SeedData.PrimaryDoctorEmail,
            SeedData.Doctors[0].FullName,
            SeedData.DoctorPassword,
            "Doctor");
        var secondDoctor = await EnsureSecondDoctorAsync();

        await EnsureDoctorProfileAsync(primaryDoctor, SeedData.Doctors[0].Department);
        await EnsureDoctorProfileAsync(secondDoctor, SeedData.Doctors[1].Department);

        foreach (var student in SeedData.Students)
        {
            var studentUser = await EnsureUserAsync(
                student.Email,
                student.FullName,
                SeedData.StudentPassword,
                "Student");
            await EnsureStudentProfileAsync(studentUser, student.Phone);
        }

        await dbContext.SaveChangesAsync();

        await SoftDeleteLegacySeedAccountsAsync();
    }

    /// <summary>
    /// The project's first demo data used @sms.local addresses. On an existing database those
    /// accounts sit next to the new @gmail.com ones and clutter the admin lists. The legacy
    /// Doctor account is renamed into the second doctor, so its profile and courses are reused;
    /// every other legacy account is soft-deleted so it drops out of the lists and can no longer
    /// sign in. No enrollment, grade or attendance row is deleted.
    /// </summary>
    private async Task<ApplicationUser> EnsureSecondDoctorAsync()
    {
        var (email, fullName, _) = SeedData.Doctors[1];

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return await EnsureUserAsync(email, fullName, SeedData.DoctorPassword, "Doctor");
        }

        var legacyDoctor = await FindLegacyUserInRoleAsync("Doctor");
        if (legacyDoctor is null)
        {
            return await EnsureUserAsync(email, fullName, SeedData.DoctorPassword, "Doctor");
        }

        legacyDoctor.Email = email;
        legacyDoctor.UserName = email;
        legacyDoctor.FullName = fullName;
        var renameResult = await userManager.UpdateAsync(legacyDoctor);
        SeedResult.EnsureSucceeded(
            renameResult,
            $"Could not rename the legacy doctor account to '{email}'.");

        if (await userManager.HasPasswordAsync(legacyDoctor))
        {
            var removeResult = await userManager.RemovePasswordAsync(legacyDoctor);
            SeedResult.EnsureSucceeded(
                removeResult,
                $"Could not reset the password of '{email}'.");
        }

        var passwordResult = await userManager.AddPasswordAsync(legacyDoctor, SeedData.DoctorPassword);
        SeedResult.EnsureSucceeded(
            passwordResult,
            $"Could not set the password of '{email}'.");

        return await EnsureUserAsync(email, fullName, SeedData.DoctorPassword, "Doctor");
    }

    private async Task SoftDeleteLegacySeedAccountsAsync()
    {
        var legacyUsers = await userManager.Users
            .Where(user => user.Email != null && user.Email.EndsWith(LegacyEmailSuffix))
            .ToListAsync();

        foreach (var legacyUser in legacyUsers)
        {
            var studentProfile = await dbContext.Students.IgnoreQueryFilters()
                .FirstOrDefaultAsync(profile => profile.UserId == legacyUser.Id);
            if (studentProfile is not null && !studentProfile.IsDeleted)
            {
                studentProfile.IsDeleted = true;
            }

            var doctorProfile = await dbContext.Doctors.IgnoreQueryFilters()
                .FirstOrDefaultAsync(profile => profile.UserId == legacyUser.Id);
            if (doctorProfile is not null && !doctorProfile.IsDeleted)
            {
                doctorProfile.IsDeleted = true;
            }

            if (!legacyUser.IsDeleted)
            {
                legacyUser.IsDeleted = true;
                var result = await userManager.UpdateAsync(legacyUser);
                SeedResult.EnsureSucceeded(
                    result,
                    $"Could not retire the legacy account '{legacyUser.Email}'.");
            }
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task<ApplicationUser?> FindLegacyUserInRoleAsync(string role)
    {
        var candidates = await userManager.Users
            .Where(user =>
                !user.IsDeleted &&
                user.Email != null &&
                user.Email.EndsWith(LegacyEmailSuffix))
            .OrderBy(user => user.CreatedAtUtc)
            .ToListAsync();

        foreach (var candidate in candidates)
        {
            if (await userManager.IsInRoleAsync(candidate, role))
            {
                return candidate;
            }
        }

        return null;
    }

    private async Task EnsureDoctorProfileAsync(ApplicationUser user, string department)
    {
        var profile = await dbContext.Doctors.IgnoreQueryFilters()
            .FirstOrDefaultAsync(doctor => doctor.UserId == user.Id);
        if (profile is null)
        {
            dbContext.Doctors.Add(new Doctor
            {
                UserId = user.Id,
                Department = department,
                CreatedAtUtc = DateTime.UtcNow
            });
            return;
        }

        if (profile.IsDeleted)
        {
            profile.IsDeleted = false;
        }

        if (string.IsNullOrWhiteSpace(profile.Department))
        {
            profile.Department = department;
        }
    }

    private async Task EnsureStudentProfileAsync(ApplicationUser user, string phone)
    {
        var profile = await dbContext.Students.IgnoreQueryFilters()
            .FirstOrDefaultAsync(student => student.UserId == user.Id);
        if (profile is null)
        {
            dbContext.Students.Add(new Student
            {
                UserId = user.Id,
                Phone = phone,
                CreatedAtUtc = DateTime.UtcNow
            });
            return;
        }

        if (profile.IsDeleted)
        {
            profile.IsDeleted = false;
        }

        if (profile.Phone != phone)
        {
            profile.Phone = phone;
        }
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
        else if (user.FullName != fullName || user.IsDeleted)
        {
            user.FullName = fullName;
            user.IsDeleted = false;
            var updateResult = await userManager.UpdateAsync(user);
            SeedResult.EnsureSucceeded(updateResult, $"Could not update the '{email}' account.");
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            SeedResult.EnsureSucceeded(roleResult, $"Could not assign the '{role}' role to '{email}'.");
        }

        return user;
    }
}
