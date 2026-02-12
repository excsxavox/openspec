using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarTablaTempHisCubPrimerCuota : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Telefonos",
                schema: "Clientes",
                table: "Contactos",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.CreateTable(
                name: "TEMP_HIS_CUB_PRIMER_CUOTA",
                schema: "Ventas",
                columns: table => new
                {
                    ID_CLIENTE_PLAN_PRODUCTO = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CMP_FECHA_PAGADA = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ID_ESTADO_DE_PAGO = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TEMP_HIS_CUB_PRIMER_CUOTA", x => x.ID_CLIENTE_PLAN_PRODUCTO);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TEMP_HIS_CUB_PRIMER_CUOTA",
                schema: "Ventas");

            migrationBuilder.AlterColumn<string>(
                name: "Telefonos",
                schema: "Clientes",
                table: "Contactos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }
    }
}
