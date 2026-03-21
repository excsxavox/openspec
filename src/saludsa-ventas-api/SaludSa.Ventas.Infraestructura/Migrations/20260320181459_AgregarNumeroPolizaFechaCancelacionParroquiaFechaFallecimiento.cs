using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarNumeroPolizaFechaCancelacionParroquiaFechaFallecimiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCancelacion",
                schema: "Ventas",
                table: "Ventas",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroPoliza",
                schema: "Ventas",
                table: "Ventas",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaFallecimiento",
                schema: "Clientes",
                table: "Intervinientes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Parroquia",
                schema: "Clientes",
                table: "ClienteDireccion",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaCancelacion",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "NumeroPoliza",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "FechaFallecimiento",
                schema: "Clientes",
                table: "Intervinientes");

            migrationBuilder.DropColumn(
                name: "Parroquia",
                schema: "Clientes",
                table: "ClienteDireccion");
        }
    }
}
