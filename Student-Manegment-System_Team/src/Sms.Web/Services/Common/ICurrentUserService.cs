namespace Sms.Web.Services.Common;

public interface ICurrentUserService
{
    string? UserId { get; }

    string? Role { get; }

    bool IsInRole(string role);
}
