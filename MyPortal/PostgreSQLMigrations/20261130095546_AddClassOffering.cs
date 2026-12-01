
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MyPortal.PostgreSQLMigrations
{
    public partial class AddClassOffering : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remove the old enrollment uniqueness constraint
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_StudentId_CourseId_AcademicYear_Term",
                table: "Enrollments");

            // Add nullable ClassOfferingId to existing enrollments
            migrationBuilder.AddColumn<int>(
                name: "ClassOfferingId",
                table: "Enrollments",
                type: "integer",
                nullable: true);

            // Create ClassOfferings table
            migrationBuilder.CreateTable(
                name: "ClassOfferings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    CourseId = table.Column<int>(type: "integer", nullable: false),

                    InstructorId = table.Column<string>(type: "text", nullable: false),

                    AcademicYear = table.Column<string>(type: "text", nullable: false),

                    Term = table.Column<string>(type: "text", nullable: false),

                    Section = table.Column<string>(type: "text", nullable: false),

                    Capacity = table.Column<int>(type: "integer", nullable: true),

                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_ClassOfferings",
                        x => x.Id);

                    table.ForeignKey(
                        name: "FK_ClassOfferings_AspNetUsers_InstructorId",
                        column: x => x.InstructorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);

                    table.ForeignKey(
                        name: "FK_ClassOfferings_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Create enrollment indexes
            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_ClassOfferingId",
                table: "Enrollments",
                column: "ClassOfferingId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_StudentId_ClassOfferingId",
                table: "Enrollments",
                columns: new[] { "StudentId", "ClassOfferingId" },
                unique: true);

            // Create class offering indexes
            migrationBuilder.CreateIndex(
                name: "IX_ClassOfferings_CourseId_AcademicYear_Term_Section",
                table: "ClassOfferings",
                columns: new[]
                {
                    "CourseId",
                    "AcademicYear",
                    "Term",
                    "Section"
                },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassOfferings_InstructorId",
                table: "ClassOfferings",
                column: "InstructorId");

            // Configure Enrollment foreign key
            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_ClassOfferings_ClassOfferingId",
                table: "Enrollments",
                column: "ClassOfferingId",
                principalTable: "ClassOfferings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Create offering for existing Web Development course
            migrationBuilder.InsertData(
                table: "ClassOfferings",
                columns: new[]
                {
                    "CourseId",
                    "InstructorId",
                    "AcademicYear",
                    "Term",
                    "Section",
                    "Capacity",
                    "IsActive"
                },
                values: new object[]
                {
                    1,
                    "ae0abba4-528b-479f-a1be-abaa5fd5dee8",
                    "2026-2027",
                    "1st Semester",
                    "A",
                    null,
                    true
                });

            // Associate existing enrollments with the new offering
            migrationBuilder.Sql(@"
                UPDATE ""Enrollments""
                SET ""ClassOfferingId"" = (
                    SELECT ""Id""
                    FROM ""ClassOfferings""
                    WHERE ""CourseId"" = 1
                      AND ""AcademicYear"" = '2026-2027'
                      AND ""Term"" = '1st Semester'
                      AND ""Section"" = 'A'
                )
                WHERE ""CourseId"" = 1
                  AND ""AcademicYear"" = '2026-2027'
                  AND ""Term"" = '1st Semester';
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remove enrollment foreign key
            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_ClassOfferings_ClassOfferingId",
                table: "Enrollments");

            // Remove class offering table
            migrationBuilder.DropTable(
                name: "ClassOfferings");

            // Remove enrollment indexes
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_ClassOfferingId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_StudentId_ClassOfferingId",
                table: "Enrollments");

            // Remove ClassOfferingId column
            migrationBuilder.DropColumn(
                name: "ClassOfferingId",
                table: "Enrollments");

            // Restore original enrollment uniqueness constraint
            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_StudentId_CourseId_AcademicYear_Term",
                table: "Enrollments",
                columns: new[]
                {
                    "StudentId",
                    "CourseId",
                    "AcademicYear",
                    "Term"
                },
                unique: true);
        }
    }
}
