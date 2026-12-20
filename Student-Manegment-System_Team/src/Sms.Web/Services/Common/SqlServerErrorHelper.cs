using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Sms.Web.Services.Common;

public static class SqlServerErrorHelper
{
    public static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 2601 or 2627 })
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsForeignKeyConstraintViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 547 })
            {
                return true;
            }
        }

        return false;
    }
}
