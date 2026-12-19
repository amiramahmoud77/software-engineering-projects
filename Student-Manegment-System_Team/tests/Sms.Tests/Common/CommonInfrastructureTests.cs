using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Sms.Web.Common;
using Sms.Web.Common.Extensions;
using Sms.Web.Services.Common;

namespace Sms.Tests.Common;

public sealed class CommonInfrastructureTests
{
    [Fact]
    public void Result_NonGenericSuccessAndFailure_ExposeOutcome()
    {
        var success = Result.Success();
        var failure = Result.Failure("Invalid request.");

        Assert.True(success.IsSuccess);
        Assert.False(failure.IsSuccess);
        Assert.Equal("Invalid request.", failure.Error);
    }

    [Fact]
    public void Result_Success_ReturnsValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Result_Failure_ReturnsErrorWithoutValue()
    {
        var result = Result<int>.Failure("Invalid request.");

        Assert.False(result.IsSuccess);
        Assert.Equal("Invalid request.", result.Error);
    }

    [Fact]
    public void PagedList_TotalPagesAndNavigationReflectCounts()
    {
        var page = new PagedList<int>
        {
            Items = [11, 12],
            PageNumber = 2,
            PageSize = 10,
            TotalCount = 21
        };

        Assert.Equal(3, page.TotalPages);
        Assert.True(page.HasPrevious);
        Assert.True(page.HasNext);
        Assert.Equal([11, 12], page.Items);
    }

    [Fact]
    public void PagedList_EmptyCollectionHasNoPages()
    {
        var page = new PagedList<int>
        {
            PageNumber = 1,
            PageSize = 10,
            TotalCount = 0
        };

        Assert.Equal(0, page.TotalPages);
        Assert.False(page.HasPrevious);
        Assert.False(page.HasNext);
    }

    [Fact]
    public void Queryable_Paginate_SkipsEarlierPages()
    {
        var result = new[] { 1, 2, 3, 4, 5 }
            .AsQueryable()
            .Paginate(page: 2, pageSize: 2)
            .ToArray();

        Assert.Equal(new[] { 3, 4 }, result);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    public void Queryable_Paginate_InvalidPageOrSize_Throws(int page, int pageSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Array.Empty<int>().AsQueryable().Paginate(page, pageSize));
    }

    [Fact]
    public void CurrentUserService_ReadsUserIdAndRoleFromClaims()
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "user-42"),
            new Claim(ClaimTypes.Role, "Doctor")
        ], "test"));
        var currentUser = new CurrentUserService(new HttpContextAccessor { HttpContext = context });

        Assert.Equal("user-42", currentUser.UserId);
        Assert.Equal("Doctor", currentUser.Role);
        Assert.True(currentUser.IsInRole("Doctor"));
        Assert.False(currentUser.IsInRole("Admin"));
    }

    [Fact]
    public void CurrentUserService_WithoutHttpContext_ReturnsUnauthenticatedState()
    {
        var currentUser = new CurrentUserService(new HttpContextAccessor());

        Assert.Null(currentUser.UserId);
        Assert.Null(currentUser.Role);
        Assert.False(currentUser.IsInRole("Admin"));
    }
}
