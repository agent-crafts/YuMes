using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YuMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MoveMcpCredentialsToProject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A shared credential has no unambiguous project owner.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM mcp_servers WHERE protected_credential IS NOT NULL OR expires_at_utc IS NOT NULL) THEN
                        RAISE EXCEPTION 'Legacy MCP credentials require a secure migration plan before upgrading.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropColumn(
                name: "expires_at_utc",
                table: "mcp_servers");

            migrationBuilder.DropColumn(
                name: "protected_credential",
                table: "mcp_servers");

            migrationBuilder.RenameColumn(
                name: "is_enabled",
                table: "mcp_servers",
                newName: "is_active");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "expires_at_utc",
                table: "project_mcp_servers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "protected_credential",
                table: "project_mcp_servers",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM project_mcp_servers WHERE protected_credential IS NOT NULL OR expires_at_utc IS NOT NULL) THEN
                        RAISE EXCEPTION 'Project MCP credentials require a secure migration plan before downgrading.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropColumn(
                name: "expires_at_utc",
                table: "project_mcp_servers");

            migrationBuilder.DropColumn(
                name: "protected_credential",
                table: "project_mcp_servers");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "mcp_servers",
                newName: "is_enabled");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "expires_at_utc",
                table: "mcp_servers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "protected_credential",
                table: "mcp_servers",
                type: "text",
                nullable: true);
        }
    }
}
