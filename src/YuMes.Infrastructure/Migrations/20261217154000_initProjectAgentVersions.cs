using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YuMes.Infrastructure.Migrations
{
    public partial class InitProjectAgentVersions : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "project_agent_versions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_catalog_version_id = table.Column<Guid>(type: "uuid", nullable: true),
                    version_number = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    instructions = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    temperature = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                    activated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_agent_versions", x => x.id);
                    table.CheckConstraint("ck_project_agent_versions_number", "version_number > 0");
                    table.CheckConstraint("ck_project_agent_versions_temperature", "temperature BETWEEN 0 AND 1");
                    table.CheckConstraint("ck_project_agent_versions_status", "status IN (0,1,2)");
                    table.CheckConstraint("ck_project_agent_versions_activation", "(status = 0 AND activated_at_utc IS NULL) OR (status <> 0 AND activated_at_utc IS NOT NULL AND lower(btrim(model)) NOT IN ('', 'unconfigured'))");
                    table.ForeignKey("FK_project_agent_versions_project_agents_project_agent_id", x => x.project_agent_id, "project_agents", "id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_project_agent_versions_agent_versions_source_catalog_version_id", x => x.source_catalog_version_id, "agent_versions", "id", onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex("one_active_version_per_project_agent", "project_agent_versions", "project_agent_id", unique: true, filter: "status = 1");
            migrationBuilder.CreateIndex("ux_project_agent_versions_number", "project_agent_versions", new[] { "project_agent_id", "version_number" }, unique: true);
            migrationBuilder.CreateIndex("IX_project_agent_versions_source_catalog_version_id", "project_agent_versions", "source_catalog_version_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("project_agent_versions");
        }
    }
}
