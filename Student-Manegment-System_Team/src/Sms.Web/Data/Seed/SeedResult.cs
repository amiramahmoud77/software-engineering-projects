using Microsoft.AspNetCore.Identity;

namespace Sms.Web.Data.Seed;

internal static class SeedResult
{
    public static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
