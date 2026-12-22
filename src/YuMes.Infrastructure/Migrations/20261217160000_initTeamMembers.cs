using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace YuMes.Infrastructure.Migrations;

public partial class InitTeamMembers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "team_members",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                icon = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                additional_instructions = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: true),
                project_id = table.Column<Guid>(type: "uuid", nullable: true),
                agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                discipline_id = table.Column<Guid>(type: "uuid", nullable: false),
                reports_to_id = table.Column<Guid>(type: "uuid", nullable: true),
                status = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_team_members", x => x.id);
                table.CheckConstraint("ck_team_members_status", "status IN (0,1,2,3,4,5)");
                table.CheckConstraint("ck_team_members_reporting", "reports_to_id <> id");
                table.CheckConstraint("ck_team_members_inactive", "is_active OR status = 0");
                table.ForeignKey(
                    name: "FK_team_members_projects_project_id",
                    column: x => x.project_id,
                    principalTable: "projects",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_team_members_agents_agent_id",
                    column: x => x.agent_id,
                    principalTable: "agents",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_team_members_disciplines_discipline_id",
                    column: x => x.discipline_id,
                    principalTable: "disciplines",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_team_members_team_members_reports_to_id",
                    column: x => x.reports_to_id,
                    principalTable: "team_members",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_team_members_agent_id", "team_members", "agent_id");
        migrationBuilder.CreateIndex("IX_team_members_discipline_id", "team_members", "discipline_id");
        migrationBuilder.CreateIndex("IX_team_members_reports_to_id", "team_members", "reports_to_id");
        migrationBuilder.CreateIndex("IX_team_members_project_id", "team_members", "project_id");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("team_members");
    }
}
