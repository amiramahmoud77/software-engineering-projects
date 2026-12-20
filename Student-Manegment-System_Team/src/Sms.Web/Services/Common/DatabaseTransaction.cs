using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Sms.Web.Data;

namespace Sms.Web.Services.Common;

public static class DatabaseTransaction
{
    public static Task<IDbContextTransaction?> BeginIfRelationalAsync(AppDbContext dbContext)
    {
        return dbContext.Database.IsRelational()
            ? BeginAsync(dbContext)
            : Task.FromResult<IDbContextTransaction?>(null);
    }

    private static async Task<IDbContextTransaction?> BeginAsync(AppDbContext dbContext)
    {
        return await dbContext.Database.BeginTransactionAsync();
    }
}
