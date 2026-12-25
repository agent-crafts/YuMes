using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace YuMes.Infrastructure.Migrations;

public partial class InitProjectAgentTools : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "project_agent_tools",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                project_agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                tool_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_project_agent_tools", x => x.id);
                table.CheckConstraint("ck_project_agent_tools_status", "status IN (0,1)");
                table.ForeignKey("FK_project_agent_tools_project_agents_project_agent_id", x => x.project_agent_id,
                    "project_agents", "id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_project_agent_tools_tools_tool_id", x => x.tool_id,
                    "tools", "id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("ux_project_agent_tools_agent_tool", "project_agent_tools",
            new[] { "project_agent_id", "tool_id" }, unique: true);
        migrationBuilder.CreateIndex("IX_project_agent_tools_tool_id", "project_agent_tools", "tool_id");

        migrationBuilder.Sql("""
            INSERT INTO project_agent_tools
                (id, project_agent_id, tool_id, status, created_at_utc, created_by, updated_at_utc, updated_by)
            SELECT gen_random_uuid(), pa.id, pt.tool_id, pt.status,
                pt.created_at_utc, pt.created_by, pt.updated_at_utc, pt.updated_by
            FROM project_tools pt
            JOIN project_agents pa ON pa.project_id = pt.project_id
            JOIN agent_tools at ON at.agent_id = pa.agent_id AND at.tool_id = pt.tool_id;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("project_agent_tools");
    }
}
