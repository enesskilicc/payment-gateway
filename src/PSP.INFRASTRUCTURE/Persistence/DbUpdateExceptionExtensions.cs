using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PSP.INFRASTRUCTURE.Persistence
{
    public static class DbUpdateExceptionExtensions
    {
        public static bool IsUniqueViolation(this DbUpdateException ex)
        {
            if (ex.InnerException is PostgresException pg)
            {
                return pg.SqlState == PostgresErrorCodes.UniqueViolation;
            }

            return false;
        }
    }
}
