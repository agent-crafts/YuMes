namespace YuMes.Infrastructure.Tests.Persistence;

/// <summary>A fact that runs only when a disposable PostgreSQL server is configured.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (!PostgresFixture.IsConfigured)
        {
            Skip = $"Set {PostgresFixture.ConnectionVariable} to a disposable PostgreSQL server to run.";
        }
    }
}
