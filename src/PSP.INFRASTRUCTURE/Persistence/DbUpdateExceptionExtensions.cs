using Microsoft.EntityFrameworkCore;


namespace PSP.INFRASTRUCTURE.Persistence
{
    public static class DbUpdateExceptionExtensions
    {
        public static bool IsUniqueViolation(this DbUpdateException ex)
        {
            const int uniqueConstraintViolation = 2627;
            const int uniqueIndexViolation = 2601;
            if (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql)
            {
                return sql.Number == uniqueConstraintViolation || sql.Number == uniqueIndexViolation;
            }

            return false;
        }
    }
}
