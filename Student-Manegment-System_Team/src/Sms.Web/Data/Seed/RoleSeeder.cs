using Microsoft.AspNetCore.Identity;

namespace Sms.Web.Data.Seed;

public sealed class RoleSeeder(RoleManager<IdentityRole> roleManager)
{
    private static readonly string[] Roles = ["Admin", "Doctor", "Student"];

    public async Task SeedAsync()
    {
        foreach (var role in Roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            SeedResult.EnsureSucceeded(result, $"Could not create the '{role}' role.");
        }
    }
}
