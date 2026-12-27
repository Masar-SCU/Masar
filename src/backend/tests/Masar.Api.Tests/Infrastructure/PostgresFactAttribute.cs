using Xunit;

namespace Masar.Api.Tests.Infrastructure;

/// <summary>
/// A test that needs a real PostgreSQL server with pgvector. Skipped unless
/// MASAR_TEST_POSTGRES holds a connection string that may create databases.
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string Variable = "MASAR_TEST_POSTGRES";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to run tests against PostgreSQL.";
        }
    }
}
