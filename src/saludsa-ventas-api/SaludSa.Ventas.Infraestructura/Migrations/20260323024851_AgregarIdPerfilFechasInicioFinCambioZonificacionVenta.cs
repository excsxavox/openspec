using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIdPerfilFechasInicioFinCambioZonificacionVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaFinCambio",
                schema: "Ventas",
                table: "ZonificacionVenta",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaInicioCambio",
                schema: "Ventas",
                table: "ZonificacionVenta",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdPerfil",
                schema: "Ventas",
                table: "ZonificacionVenta",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaFinCambio",
                schema: "Ventas",
                table: "ZonificacionVenta");

            migrationBuilder.DropColumn(
                name: "FechaInicioCambio",
                schema: "Ventas",
                table: "ZonificacionVenta");

            migrationBuilder.DropColumn(
                name: "IdPerfil",
                schema: "Ventas",
                table: "ZonificacionVenta");
        }
    }
}
