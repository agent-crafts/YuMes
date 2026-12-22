using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YuMes.Infrastructure.Migrations;

public partial class AssociateAgentDepartments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "department_id", table: "agents", type: "uuid", nullable: false);
        migrationBuilder.CreateIndex(
            name: "ix_agents_department_id", table: "agents", column: "department_id");
        migrationBuilder.AddForeignKey(
            name: "FK_agents_departments_department_id", table: "agents",
            column: "department_id", principalTable: "departments", principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_agents_departments_department_id", table: "agents");
        migrationBuilder.DropIndex(name: "ix_agents_department_id", table: "agents");
        migrationBuilder.DropColumn(name: "department_id", table: "agents");
    }
}
