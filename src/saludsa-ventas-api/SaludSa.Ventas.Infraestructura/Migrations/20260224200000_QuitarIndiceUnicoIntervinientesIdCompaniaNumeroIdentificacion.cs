using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class QuitarIndiceUnicoIntervinientesIdCompaniaNumeroIdentificacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eliminar el índice único que impedía repetir (IdCompania, NumeroIdentificacion)
            migrationBuilder.DropIndex(
                name: "IX_Intervinientes_IdCompania_NumeroIdentificacion",
                schema: "Clientes",
                table: "Intervinientes");

            // Crear el mismo índice pero sin restricción única (para búsquedas)
            migrationBuilder.CreateIndex(
                name: "IX_Intervinientes_IdCompania_NumeroIdentificacion",
                schema: "Clientes",
                table: "Intervinientes",
                columns: new[] { "IdCompania", "NumeroIdentificacion" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Intervinientes_IdCompania_NumeroIdentificacion",
                schema: "Clientes",
                table: "Intervinientes");

            migrationBuilder.CreateIndex(
                name: "IX_Intervinientes_IdCompania_NumeroIdentificacion",
                schema: "Clientes",
                table: "Intervinientes",
                columns: new[] { "IdCompania", "NumeroIdentificacion" },
                unique: true,
                filter: "[NumeroIdentificacion] IS NOT NULL");
        }
    }
}
