using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarFechasVigenciaIncentivosRegla : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaFinVigencia",
                schema: "Incentivos",
                table: "Regla",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaInicioVigencia",
                schema: "Incentivos",
                table: "Regla",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaFinVigencia",
                schema: "Incentivos",
                table: "Regla");

            migrationBuilder.DropColumn(
                name: "FechaInicioVigencia",
                schema: "Incentivos",
                table: "Regla");
        }
    }
}
