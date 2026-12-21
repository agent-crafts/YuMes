using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace YuMes.Infrastructure.Migrations;

public partial class InitProjectTools : Migration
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
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("project_tools");
    }
}
