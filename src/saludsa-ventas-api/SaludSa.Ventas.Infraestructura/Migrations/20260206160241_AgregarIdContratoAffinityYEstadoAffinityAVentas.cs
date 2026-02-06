using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIdContratoAffinityYEstadoAffinityAVentas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EstadoAffinity",
                schema: "Ventas",
                table: "Ventas",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "IdContratoAffinity",
                schema: "Ventas",
                table: "Ventas",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EstadoAffinity",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "IdContratoAffinity",
                schema: "Ventas",
                table: "Ventas");
        }
    }
}
