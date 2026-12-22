using Microsoft.EntityFrameworkCore;
using Npgsql;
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
            "20261217131000_initDepartments",
            "20261217140000_initMcpServers",
            "20261217141000_initProject",
            "20261217142000_initProjectMcpServer",
            "20261217150000_initTools",
            "20261217150500_initToolPermissions",
            "20261217151000_initProjectTools",
            "20261217152000_initAgent",
            "20261217153000_initProjectAgents",
            "20261217160000_initTeamMembers"
        };
        Assert.Equal(
            expectedMigrationIds,
            migrationsAssembly.Migrations.Keys.OrderBy(id => id, StringComparer.Ordinal));

        foreach (var migrationId in expectedMigrationIds)
        {
            var migration = migrationsAssembly.CreateMigration(
                migrationsAssembly.Migrations[migrationId],
                db.Database.ProviderName!);

            var department = migration.TargetModel.FindEntityType("YuMes.Domain.Entities.Department");
            if (migrationId == "20261217130000_initUsers")
                Assert.Null(department);
            else
                Assert.NotNull(department);

            if (migrationId == "20261217131000_initDepartments")
            {
                var table = Assert.Single(migration.UpOperations.OfType<CreateTableOperation>());
                Assert.Equal("departments", table.Name);
                var drop = Assert.Single(migration.DownOperations.OfType<DropTableOperation>());
                Assert.Equal("departments", drop.Name);
            }
            else
            {
                Assert.DoesNotContain(migration.UpOperations.OfType<CreateTableOperation>(), table => table.Name == "departments");
                Assert.DoesNotContain(migration.DownOperations.OfType<DropTableOperation>(), table => table.Name == "departments");
            }

            var permissions = migration.TargetModel.FindEntityType("YuMes.Domain.Entities.ToolPermission");
            if (string.CompareOrdinal(migrationId, "20261217150500_initToolPermissions") < 0)
                Assert.Null(permissions);
            else
                Assert.NotNull(permissions);

            if (migrationId == "20261217150500_initToolPermissions")
            {
                var table = Assert.Single(migration.UpOperations.OfType<CreateTableOperation>());
                Assert.Equal("tool_permissions", table.Name);
                var foreignKey = Assert.Single(table.ForeignKeys);
                Assert.Equal("tools", foreignKey.PrincipalTable);
                Assert.Equal(ReferentialAction.Cascade, foreignKey.OnDelete);
                var index = Assert.Single(migration.UpOperations.OfType<CreateIndexOperation>());
                Assert.True(index.IsUnique);
                Assert.Equal(new[] { "tool_id", "role" }, index.Columns);
                var drop = Assert.Single(migration.DownOperations.OfType<DropTableOperation>());
                Assert.Equal("tool_permissions", drop.Name);
            }
            else
            {
                Assert.DoesNotContain(migration.UpOperations.OfType<CreateTableOperation>(), table => table.Name == "tool_permissions");
                Assert.DoesNotContain(migration.DownOperations.OfType<DropTableOperation>(), table => table.Name == "tool_permissions");
            }

            var tool = migration.TargetModel.FindEntityType("YuMes.Domain.Entities.Tool");
            if (tool is not null)
                Assert.Null(tool.FindProperty("Status"));

            var agent = migration.TargetModel.FindEntityType("YuMes.Domain.Entities.Agent");
            if (agent is not null)
            {
                Assert.Null(agent.FindProperty("Status"));
                Assert.Null(agent.FindProperty("DeletedAtUtc"));
                Assert.NotNull(agent.FindProperty("IsActive"));
            }

            Assert.All(migration.UpOperations, operation =>
                Assert.True(
                    operation is CreateTableOperation or CreateIndexOperation,
                    $"{migrationId} contains a non-initial operation: {operation.GetType().Name}"));
        }
    }

    [PostgreSqlFact]
    public async Task Fresh_schema_creates_project_tool_status_without_global_status_or_grants()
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
            await db.Database.MigrateAsync();

            Assert.Contains("20261217151000_initProjectTools", await db.Database.GetAppliedMigrationsAsync());
            Assert.Empty(await db.ProjectTools.AsNoTracking().ToListAsync());
            Assert.Contains("20261217153000_initProjectAgents", await db.Database.GetAppliedMigrationsAsync());
            Assert.Empty(await db.ProjectAgents.AsNoTracking().ToListAsync());

            await using var columns = new NpgsqlCommand("""
                SELECT table_name
                FROM information_schema.columns
                WHERE table_schema = @schema
                  AND table_name IN ('tools', 'project_tools')
                  AND column_name = 'status'
                """, admin);
            columns.Parameters.AddWithValue("schema", schema);
            await using (var reader = await columns.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());
                Assert.Equal("project_tools", reader.GetString(0));
                Assert.False(await reader.ReadAsync());
            }

            await db.GetService<IMigrator>().MigrateAsync("20261217150500_initToolPermissions");
            Assert.Empty(await db.Set<YuMes.Domain.Entities.ToolPermission>().AsNoTracking().ToListAsync());
            Assert.DoesNotContain("20261217151000_initProjectTools", await db.Database.GetAppliedMigrationsAsync());
            await db.GetService<IMigrator>().MigrateAsync("20261217150000_initTools");
            await using var permissionTable = new NpgsqlCommand("""
                SELECT table_name FROM information_schema.tables
                WHERE table_schema = @schema AND table_name = 'tool_permissions'
                """, admin);
            permissionTable.Parameters.AddWithValue("schema", schema);
            Assert.Null(await permissionTable.ExecuteScalarAsync());
            Assert.Empty(await db.Departments.AsNoTracking().ToListAsync());
            Assert.DoesNotContain("20261217151000_initProjectTools", await db.Database.GetAppliedMigrationsAsync());

            // The rollback drops only the project association; it never recreates a global status.
            Assert.Null(await columns.ExecuteScalarAsync());
            await db.Database.MigrateAsync();
            Assert.Empty(await db.ProjectTools.AsNoTracking().ToListAsync());
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP SCHEMA {schema} CASCADE", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

}
