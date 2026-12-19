namespace Sms.Web.Common.Extensions;

public static class QueryableExtensions
{
    public static IQueryable<T> Paginate<T>(this IQueryable<T> query, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page), "Page number must be greater than zero.");
        }

        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");
        }

        return query.Skip(checked((page - 1) * pageSize)).Take(pageSize);
    }
}
