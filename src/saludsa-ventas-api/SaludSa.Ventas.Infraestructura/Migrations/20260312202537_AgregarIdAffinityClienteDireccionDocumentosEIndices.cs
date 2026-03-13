using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIdAffinityClienteDireccionDocumentosEIndices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdAffinity",
                schema: "Ventas",
                table: "Documentos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdAffinity",
                schema: "Clientes",
                table: "ClienteDireccion",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Intervinientes_IdAffinity",
                schema: "Clientes",
                table: "Intervinientes",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_IdAffinity",
                schema: "Ventas",
                table: "Documentos",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Contactos_IdAffinity",
                schema: "Clientes",
                table: "Contactos",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_IdAffinity",
                schema: "Clientes",
                table: "Clientes",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClienteDireccion_IdAffinity",
                schema: "Clientes",
                table: "ClienteDireccion",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Intervinientes_IdAffinity",
                schema: "Clientes",
                table: "Intervinientes");

            migrationBuilder.DropIndex(
                name: "IX_Documentos_IdAffinity",
                schema: "Ventas",
                table: "Documentos");

            migrationBuilder.DropIndex(
                name: "IX_Contactos_IdAffinity",
                schema: "Clientes",
                table: "Contactos");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_IdAffinity",
                schema: "Clientes",
                table: "Clientes");

            migrationBuilder.DropIndex(
                name: "IX_ClienteDireccion_IdAffinity",
                schema: "Clientes",
                table: "ClienteDireccion");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                schema: "Ventas",
                table: "Documentos");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                schema: "Clientes",
                table: "ClienteDireccion");
        }
    }
}
