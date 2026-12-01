
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyPortal.PostgreSQLMigrations
{
    public partial class AddGradeAuditFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Grades",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecordedByUserId",
                table: "Grades",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByUserId",
                table: "Grades",
                type: "text",
                nullable: true);

            // Preserve existing grade dates using UpdatedAt
            migrationBuilder.Sql(
                "UPDATE \"Grades\" SET \"CreatedAt\" = \"UpdatedAt\" WHERE \"CreatedAt\" IS NULL;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Grades",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Grades");

            migrationBuilder.DropColumn(
                name: "RecordedByUserId",
                table: "Grades");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "Grades");
        }
    }
}
