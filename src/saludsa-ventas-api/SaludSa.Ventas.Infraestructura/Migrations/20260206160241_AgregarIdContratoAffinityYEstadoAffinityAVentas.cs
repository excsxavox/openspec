using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIdContratoAffinityYEstadoAffinityAVentas : Migration
    {
        private const string SchemaVentas = "Ventas";
        private const string TablaVentas = "Ventas";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EstadoAffinity",
                schema: SchemaVentas,
                table: TablaVentas,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "IdContratoAffinity",
                schema: SchemaVentas,
                table: TablaVentas,
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EstadoAffinity",
                schema: SchemaVentas,
                table: TablaVentas);

            migrationBuilder.DropColumn(
                name: "IdContratoAffinity",
                schema: SchemaVentas,
                table: TablaVentas);
        }
    }
}
