using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace YuMes.Infrastructure.Migrations;

public partial class ProjectToolAvailability : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "project_tools",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                tool_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_project_tools", x => x.id);
                table.CheckConstraint("ck_project_tools_status", "status IN (0,1)");
                table.ForeignKey("FK_project_tools_projects_project_id", x => x.project_id,
                    "projects", "id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_project_tools_tools_tool_id", x => x.tool_id,
                    "tools", "id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex("ux_project_tools_project_tool", "project_tools",
            new[] { "project_id", "tool_id" }, unique: true);
        migrationBuilder.CreateIndex("IX_project_tools_tool_id", "project_tools", "tool_id");

        // Preserve the prior global status within existing active projects.
        // MCP tools are copied only to projects with an existing integration configuration.
        // Disabled integrations still prevent execution until separately enabled.
        migrationBuilder.Sql("""
            INSERT INTO project_tools (id, project_id, tool_id, status, created_at_utc)
            SELECT gen_random_uuid(), p.id, t.id, t.status, CURRENT_TIMESTAMP
            FROM projects p CROSS JOIN tools t
            WHERE p.is_active AND t.deleted_at_utc IS NULL AND
                (t.type = 0 OR (t.type = 1 AND EXISTS (
                    SELECT 1 FROM mcp_tools mt
                    JOIN project_mcp_servers ps ON ps.mcp_server_id = mt.mcp_server_id
                    WHERE mt.tool_id = t.id AND ps.project_id = p.id)));
            """);

        migrationBuilder.DropCheckConstraint("ck_tools_status", "tools");
        migrationBuilder.DropColumn("status", "tools");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Project-specific choices cannot be represented by a global flag.
        // Fail closed on downgrade rather than broadening authorization.
        migrationBuilder.AddColumn<int>("status", "tools", type: "integer", nullable: false, defaultValue: 1);
        migrationBuilder.AddCheckConstraint("ck_tools_status", "tools", "status IN (0,1)");
        migrationBuilder.DropTable("project_tools");
    }
}
