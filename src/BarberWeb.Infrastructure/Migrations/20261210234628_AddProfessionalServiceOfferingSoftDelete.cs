using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberWeb.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProfessionalServiceOfferingSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                table: "ProfessionalOfferings",
                type: "decimal(6,2)",
                precision: 6,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(65,30)");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                table: "ProfessionalOfferings",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ActiveOffering",
                table: "ProfessionalOfferings",
                type: "int",
                nullable: true,
                computedColumnSql: "CASE WHEN `DeletedAt` IS NULL THEN 1 ELSE NULL END",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalOfferings_ProfessionalId_ServiceId_ActiveOffering",
                table: "ProfessionalOfferings",
                columns: new[] { "ProfessionalId", "ServiceId", "ActiveOffering" },
                unique: true);

            // Só depois de criar o índice composto: o MySQL recusa remover o índice que
            // sustenta a FK de ProfessionalId enquanto nenhum outro o substitui (erro 1553).
            migrationBuilder.DropIndex(
                name: "IX_ProfessionalOfferings_ProfessionalId",
                table: "ProfessionalOfferings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Recria o índice da FK antes de remover o composto (mesmo motivo do Up).
            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalOfferings_ProfessionalId",
                table: "ProfessionalOfferings",
                column: "ProfessionalId");

            migrationBuilder.DropIndex(
                name: "IX_ProfessionalOfferings_ProfessionalId_ServiceId_ActiveOffering",
                table: "ProfessionalOfferings");

            migrationBuilder.DropColumn(
                name: "ActiveOffering",
                table: "ProfessionalOfferings");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "ProfessionalOfferings");

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                table: "ProfessionalOfferings",
                type: "decimal(65,30)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(6,2)",
                oldPrecision: 6,
                oldScale: 2);
        }
    }
}
