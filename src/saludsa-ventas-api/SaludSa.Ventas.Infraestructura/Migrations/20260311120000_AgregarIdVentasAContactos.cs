using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    [Migration("20260311120000_AgregarIdVentasAContactos")]
    public partial class AgregarIdVentasAContactos : Migration
    {
        private const string SchemaClientes = "Clientes";
        private const string TablaContactos = "Contactos";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "IdVentas",
                schema: SchemaClientes,
                table: TablaContactos,
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contactos_IdVentas",
                schema: SchemaClientes,
                table: TablaContactos,
                column: "IdVentas");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Contactos_IdVentas",
                schema: SchemaClientes,
                table: TablaContactos);

            migrationBuilder.DropColumn(
                name: "IdVentas",
                schema: SchemaClientes,
                table: TablaContactos);
        }
    }
}
