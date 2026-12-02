using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEnrollments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Enrollments_Id_CourseVersionId",
                schema: "learning",
                table: "Enrollments",
                columns: new[] { "Id", "CourseVersionId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Enrollments_Status",
                schema: "learning",
                table: "Enrollments",
                sql: "[Status] IN ('Active', 'Withdrawn', 'Completed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropUniqueConstraint(
                name: "AK_Enrollments_Id_CourseVersionId",
                schema: "learning",
                table: "Enrollments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Enrollments_Status",
                schema: "learning",
                table: "Enrollments");
        }
    }
}
