using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarTablaTempHisCubPrimerCuotaInt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TEMP_HIS_CUB_PRIMER_CUOTA_INT",
                schema: "Ventas",
                columns: table => new
                {
                    ID_CLIENTE_PLAN_PRODUCTO = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CMP_FECHA_PAGADA = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CMP_MONTO = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TIENE_PAGO_PRIMERA_CUOTA = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TEMP_HIS_CUB_PRIMER_CUOTA_INT", x => x.ID_CLIENTE_PLAN_PRODUCTO);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TEMP_HIS_CUB_PRIMER_CUOTA_INT",
                schema: "Ventas");
        }
    }
}
