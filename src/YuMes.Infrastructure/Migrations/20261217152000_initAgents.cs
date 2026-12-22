using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace YuMes.Infrastructure.Migrations;

public partial class InitAgents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "agents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                normalized_name = table.Column<string>(type: "text", nullable: true, computedColumnSql: "lower(name)", stored: true),
                department_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_agents", x => x.id);
                table.ForeignKey(
                    name: "FK_agents_departments_department_id",
                    column: x => x.department_id,
                    principalTable: "departments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("ix_agents_department_id", "agents", "department_id");

        migrationBuilder.CreateIndex(
            name: "ux_agents_live_name",
            table: "agents",
            column: "normalized_name",
            unique: true,
            filter: "is_active");

        migrationBuilder.CreateTable(
            name: "agent_versions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                version_number = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                instructions = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                temperature = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                activated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_agent_versions", x => x.id);
                table.CheckConstraint("ck_agent_versions_activation", "(status = 0 AND activated_at_utc IS NULL) OR (status <> 0 AND activated_at_utc IS NOT NULL AND lower(btrim(model)) NOT IN ('', 'unconfigured'))");
                table.CheckConstraint("ck_agent_versions_number", "version_number > 0");
                table.CheckConstraint("ck_agent_versions_status", "status IN (0,1,2)");
                table.CheckConstraint("ck_agent_versions_temperature", "temperature BETWEEN 0 AND 1");
                table.ForeignKey(
                    name: "FK_agent_versions_agents_agent_id",
                    column: x => x.agent_id,
                    principalTable: "agents",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "one_active_version_per_agent",
            table: "agent_versions",
            column: "agent_id",
            unique: true,
            filter: "status = 1");
        migrationBuilder.CreateIndex(
            name: "ux_agent_versions_number",
            table: "agent_versions",
            columns: new[] { "agent_id", "version_number" },
            unique: true);

        migrationBuilder.CreateTable(
            name: "agent_tools",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                tool_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_agent_tools", x => x.id);
                table.ForeignKey(
                    name: "FK_agent_tools_agents_agent_id",
                    column: x => x.agent_id,
                    principalTable: "agents",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_agent_tools_tools_tool_id",
                    column: x => x.tool_id,
                    principalTable: "tools",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            "ux_agent_tools_agent_tool",
            "agent_tools",
            new[] { "agent_id", "tool_id" },
            unique: true);
        migrationBuilder.CreateIndex("IX_agent_tools_tool_id", "agent_tools", "tool_id");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("agent_tools");
        migrationBuilder.DropTable("agent_versions");
        migrationBuilder.DropTable("agents");
    }
}
