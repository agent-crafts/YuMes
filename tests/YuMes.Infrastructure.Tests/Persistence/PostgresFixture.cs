using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using YuMes.Infrastructure;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Tests.Persistence;

/// <summary>
/// Creates one disposable database on the server named by YUMES_TEST_POSTGRES, applies the migrations and drops
/// the database afterwards. Point the variable only at a disposable PostgreSQL server, never a shared database.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string ConnectionVariable = "YUMES_TEST_POSTGRES";

    private string? databaseName;
    private NpgsqlConnectionStringBuilder? serverConnection;

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(
        Environment.GetEnvironmentVariable(ConnectionVariable));

    public ServiceProvider Services { get; private set; } = null!;

    /// <summary>The SQL text of every command EF Core executed, so tests can assert what reaches the database.</summary>
    public SqlCommandLog Commands { get; } = new();

    public async Task InitializeAsync()
    {
        if (!IsConfigured)
        {
            return;
        }

        serverConnection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable(ConnectionVariable))
        {
            Database = "postgres",
        };
        databaseName = $"yumes_test_{Guid.NewGuid():N}";
        await ExecuteOnServerAsync($"CREATE DATABASE {databaseName}");

        var databaseConnection = new NpgsqlConnectionStringBuilder(serverConnection.ConnectionString)
        {
            Database = databaseName,
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:YuMes"] = databaseConnection.ConnectionString,
            })
            .Build();
        Services = new ServiceCollection()
            .AddLogging(logging => logging.SetMinimumLevel(LogLevel.Information).AddProvider(Commands))
            .AddInfrastructure(configuration)
            .BuildServiceProvider();

        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (databaseName is null)
        {
            return;
        }

        await Services.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
    }

    public async Task ExecuteAsync(string sql)
    {
        var builder = new NpgsqlConnectionStringBuilder(serverConnection!.ConnectionString)
        {
            Database = databaseName,
        };
        await RunAsync(builder.ConnectionString, sql);
    }

    private Task ExecuteOnServerAsync(string sql) => RunAsync(serverConnection!.ConnectionString, sql);

    private static async Task RunAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

public sealed class SqlCommandLog : ILoggerProvider
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> commands = new();

    public IReadOnlyList<string> Snapshot() => [.. commands];

    public ILogger CreateLogger(string categoryName) =>
        categoryName == "Microsoft.EntityFrameworkCore.Database.Command" ? new Capture(commands) : NullLogger.Instance;

    public void Dispose()
    {
    }

    private sealed class Capture(System.Collections.Concurrent.ConcurrentQueue<string> commands) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) => commands.Enqueue(formatter(state, exception));
    }
}
