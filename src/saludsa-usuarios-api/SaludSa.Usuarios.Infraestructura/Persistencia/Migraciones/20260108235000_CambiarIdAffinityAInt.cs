using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class CambiarIdAffinityAInt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eliminar la columna IdAffinity y recrearla con el tipo int
            // SQL Server no puede cambiar directamente de uniqueidentifier a int
            
            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "Lugares");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "JerarquiaZonas");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "CompaniaNegocios");

            // Recrear las columnas con el tipo int
            migrationBuilder.AddColumn<int>(
                name: "IdAffinity",
                table: "Usuarios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdAffinity",
                table: "Lugares",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdAffinity",
                table: "JerarquiaZonas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdAffinity",
                table: "CompaniaNegocios",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Eliminar la columna IdAffinity (tipo int) y recrearla con el tipo uniqueidentifier
            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "Lugares");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "JerarquiaZonas");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "CompaniaNegocios");

            // Recrear las columnas con el tipo uniqueidentifier
            migrationBuilder.AddColumn<Guid>(
                name: "IdAffinity",
                table: "Usuarios",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdAffinity",
                table: "Lugares",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdAffinity",
                table: "JerarquiaZonas",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdAffinity",
                table: "CompaniaNegocios",
                type: "uniqueidentifier",
                nullable: true);
        }
    }
}
