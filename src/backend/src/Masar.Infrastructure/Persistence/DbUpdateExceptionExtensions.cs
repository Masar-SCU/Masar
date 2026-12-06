using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Masar.Infrastructure.Persistence;

internal static class DbUpdateExceptionExtensions
{
    /// <summary>True when PostgreSQL rejected the write on the named unique index.</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception, string? indexName = null) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
        } postgres
        && (indexName is null || postgres.ConstraintName == indexName);
}
