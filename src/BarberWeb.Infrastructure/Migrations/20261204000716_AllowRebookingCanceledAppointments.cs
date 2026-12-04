using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberWeb.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AllowRebookingCanceledAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_ProfessionalId_StartDate_EndDate",
                table: "Appointments");

            migrationBuilder.AddColumn<int>(
                name: "ActiveSlot",
                table: "Appointments",
                type: "int",
                nullable: true,
                computedColumnSql: "CASE WHEN `CanceledAt` IS NULL THEN 1 ELSE NULL END",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ProfessionalId_StartDate_EndDate_ActiveSlot",
                table: "Appointments",
                columns: new[] { "ProfessionalId", "StartDate", "EndDate", "ActiveSlot" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_ProfessionalId_StartDate_EndDate_ActiveSlot",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "ActiveSlot",
                table: "Appointments");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ProfessionalId_StartDate_EndDate",
                table: "Appointments",
                columns: new[] { "ProfessionalId", "StartDate", "EndDate" },
                unique: true);
        }
    }
}
