using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using YuMes.Infrastructure.Persistence;

namespace YuMes.IntegrationTests.Repositories;

public class FreshMigrationTests
{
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
            "20261217150000_initTools",
            "20261217160000_initMigrations",
            "20261220081832_AddProjectMcpServers",
            "20261220085016_MoveMcpCredentialsToProject"
        };
        Assert.Equal(
            expectedMigrationIds,
            migrationsAssembly.Migrations.Keys.OrderBy(id => id, StringComparer.Ordinal));

        foreach (var migrationId in expectedMigrationIds.Take(5))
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
}
