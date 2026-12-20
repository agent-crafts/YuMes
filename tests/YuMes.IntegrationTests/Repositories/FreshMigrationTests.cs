using Microsoft.EntityFrameworkCore;
using Npgsql;
using YuMes.Domain.Enums;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using YuMes.Infrastructure.Persistence;

namespace YuMes.IntegrationTests.Repositories;

public class FreshMigrationTests
{
    [Fact]
    public void Model_matches_the_migration_snapshot()
    {
        var options = new DbContextOptionsBuilder<YuMesDbContext>()
            .UseNpgsql("Host=localhost;Database=yumes_test;Username=yumes_test;Password=yumes_test")
            .Options;
        using var db = new YuMesDbContext(options);
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Fresh_database_baseline_migrations_have_the_requested_order_and_create_schema()
    {
        var options = new DbContextOptionsBuilder<YuMesDbContext>()
            .UseNpgsql("Host=localhost;Database=yumes_test;Username=yumes_test;Password=yumes_test")
            .Options;
        using var db = new YuMesDbContext(options);
        var migrationsAssembly = db.GetService<IMigrationsAssembly>();

        var expectedMigrationIds = new[]
        {
            "20261217130000_initUsers",
            "20261217140000_initMcpServers",
            "20261217141000_initProject",
            "20261217142000_initProjectMcpServer",
            "20261217150000_initTools",
            "20261217160000_initMigrations"
        };
        Assert.Equal(
            expectedMigrationIds.Append("20261221010000_ProjectToolAvailability"),
            migrationsAssembly.Migrations.Keys.OrderBy(id => id, StringComparer.Ordinal));

        foreach (var migrationId in expectedMigrationIds)
        {
            var migration = migrationsAssembly.CreateMigration(
                migrationsAssembly.Migrations[migrationId],
                db.Database.ProviderName!);

            Assert.All(migration.UpOperations, operation =>
                Assert.True(
                    operation is CreateTableOperation or CreateIndexOperation,
                    $"{migrationId} contains a non-initial operation: {operation.GetType().Name}"));
        }
    }

    [PostgreSqlFact]
    public async Task Upgrade_copies_old_status_only_to_eligible_existing_projects()
    {
        var connection = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES")!;
        var schema = "tool_migration_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(connection);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE SCHEMA {schema}", admin))
            await create.ExecuteNonQueryAsync();

        try
        {
            var isolated = new NpgsqlConnectionStringBuilder(connection) { SearchPath = schema };
            var options = new DbContextOptionsBuilder<YuMesDbContext>()
                .UseNpgsql(isolated.ConnectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", schema))
                .Options;
            await using var db = new YuMesDbContext(options);
            await db.GetService<IMigrator>().MigrateAsync("20261217160000_initMigrations");
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            var native = Guid.NewGuid();
            var remote = Guid.NewGuid();
            var disabled = Guid.NewGuid();
            var retired = Guid.NewGuid();
            var server = Guid.NewGuid();

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO projects (id, name, is_active, created_at_utc)
                VALUES ({first}, 'First', true, now()), ({second}, 'Second', true, now());
                INSERT INTO tools (id, name, display_name, description, type, status, created_at_utc, input_schema, deleted_at_utc)
                VALUES ({native}, 'native', 'Native', 'Test', 0, 0, now(), NULL, NULL),
                       ({remote}, 'remote', 'Remote', 'Test', 1, 0, now(), jsonb_build_object('type','object'), NULL),
                       ({disabled}, 'disabled', 'Disabled', 'Test', 0, 1, now(), NULL, NULL),
                       ({retired}, 'retired', 'Retired', 'Test', 0, 0, now(), NULL, now());
                INSERT INTO mcp_servers (id, name, endpoint, authentication_type, icon, is_active, created_at_utc)
                VALUES ({server}, 'Test', 'https://example.org/mcp', 0, 'github', true, now());
                INSERT INTO mcp_tools (id, tool_id, mcp_server_id, remote_name, created_at_utc)
                VALUES ({Guid.NewGuid()}, {remote}, {server}, 'test', now());
                INSERT INTO project_mcp_servers (id, project_id, mcp_server_id, is_enabled, settings, created_at_utc)
                VALUES ({Guid.NewGuid()}, {first}, {server}, true, jsonb_build_object()::text, now());
                """);
            await db.Database.MigrateAsync();
            var assignments = await db.ProjectTools.AsNoTracking().ToListAsync();
            Assert.Equal(5, assignments.Count);
            Assert.Equal(2, assignments.Count(x => x.ToolId == native && x.Status == ToolStatus.Active));
            Assert.Single(assignments, x => x.ToolId == remote && x.ProjectId == first && x.Status == ToolStatus.Active);
            Assert.DoesNotContain(assignments, x => x.ToolId == remote && x.ProjectId == second);
            Assert.Equal(2, assignments.Count(x => x.ToolId == disabled && x.Status == ToolStatus.Disabled));
            Assert.DoesNotContain(assignments, x => x.ToolId == retired);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP SCHEMA {schema} CASCADE", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

}
