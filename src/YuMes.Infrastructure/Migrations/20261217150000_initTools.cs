using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace YuMes.Infrastructure.Migrations;

public partial class InitTools : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tools",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                deleted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                input_schema = table.Column<string>(type: "jsonb", nullable: true),
                type = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tools", x => x.id);
                table.CheckConstraint("ck_tools_type", "type IN (0,1)");
                table.CheckConstraint("ck_tools_status", "status IN (0,1)");
                table.CheckConstraint("ck_tools_mcp_schema", "type <> 1 OR input_schema IS NOT NULL");
            });

        migrationBuilder.CreateIndex(
            name: "ux_tools_native_name",
            table: "tools",
            column: "name",
            unique: true,
            filter: "type = 0");

        migrationBuilder.CreateTable(
            name: "mcp_tools",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                tool_id = table.Column<Guid>(type: "uuid", nullable: false),
                mcp_server_id = table.Column<Guid>(type: "uuid", nullable: false),
                remote_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_mcp_tools", x => x.id);
                table.ForeignKey(
                    name: "FK_mcp_tools_tools_tool_id",
                    column: x => x.tool_id,
                    principalTable: "tools",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_mcp_tools_mcp_servers_mcp_server_id",
                    column: x => x.mcp_server_id,
                    principalTable: "mcp_servers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("ux_mcp_tools_tool_id", "mcp_tools", "tool_id", unique: true);
        migrationBuilder.CreateIndex(
            "ux_mcp_tools_server_remote_name",
            "mcp_tools",
            new[] { "mcp_server_id", "remote_name" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("mcp_tools");
        migrationBuilder.DropTable("tools");
    }
}
