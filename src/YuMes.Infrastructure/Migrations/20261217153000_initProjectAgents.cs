using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace YuMes.Infrastructure.Migrations;

public partial class InitProjectAgents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "project_agents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_project_agents", x => x.id);
                table.CheckConstraint("ck_project_agents_status", "status IN (0,1)");
                table.ForeignKey("FK_project_agents_projects_project_id", x => x.project_id,
                    "projects", "id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_project_agents_agents_agent_id", x => x.agent_id,
                    "agents", "id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex("ux_project_agents_project_agent", "project_agents",
            new[] { "project_id", "agent_id" }, unique: true);
        migrationBuilder.CreateIndex("IX_project_agents_agent_id", "project_agents", "agent_id");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("project_agents");
    }
}
