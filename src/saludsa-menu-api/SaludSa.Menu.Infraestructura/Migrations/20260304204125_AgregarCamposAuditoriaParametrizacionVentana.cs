using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Menu.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCamposAuditoriaParametrizacionVentana : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCreacion",
                table: "ParametrizacionVentana",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEliminacion",
                table: "ParametrizacionVentana",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaModificacion",
                table: "ParametrizacionVentana",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "UsuarioCreacion",
                table: "ParametrizacionVentana",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UsuarioEliminacion",
                table: "ParametrizacionVentana",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsuarioModificacion",
                table: "ParametrizacionVentana",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaCreacion",
                table: "ParametrizacionVentana");

            migrationBuilder.DropColumn(
                name: "FechaEliminacion",
                table: "ParametrizacionVentana");

            migrationBuilder.DropColumn(
                name: "FechaModificacion",
                table: "ParametrizacionVentana");

            migrationBuilder.DropColumn(
                name: "UsuarioCreacion",
                table: "ParametrizacionVentana");

            migrationBuilder.DropColumn(
                name: "UsuarioEliminacion",
                table: "ParametrizacionVentana");

            migrationBuilder.DropColumn(
                name: "UsuarioModificacion",
                table: "ParametrizacionVentana");
        }
    }
}
