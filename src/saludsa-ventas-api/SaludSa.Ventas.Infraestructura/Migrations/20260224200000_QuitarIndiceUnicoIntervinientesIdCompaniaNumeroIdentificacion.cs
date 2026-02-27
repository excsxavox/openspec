using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class QuitarIndiceUnicoIntervinientesIdCompaniaNumeroIdentificacion : Migration
    {
        private const string NombreIndiceIntervinientesIdCompaniaNumeroIdentificacion = "IX_Intervinientes_IdCompania_NumeroIdentificacion";
        private const string SchemaClientes = "Clientes";
        private const string TablaIntervinientes = "Intervinientes";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eliminar el índice único que impedía repetir (IdCompania, NumeroIdentificacion)
            migrationBuilder.DropIndex(
                name: NombreIndiceIntervinientesIdCompaniaNumeroIdentificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes);

            // Crear el mismo índice pero sin restricción única (para búsquedas)
            migrationBuilder.CreateIndex(
                name: NombreIndiceIntervinientesIdCompaniaNumeroIdentificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                columns: new[] { "IdCompania", "NumeroIdentificacion" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: NombreIndiceIntervinientesIdCompaniaNumeroIdentificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes);

            migrationBuilder.CreateIndex(
                name: NombreIndiceIntervinientesIdCompaniaNumeroIdentificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                columns: new[] { "IdCompania", "NumeroIdentificacion" },
                unique: true,
                filter: "[NumeroIdentificacion] IS NOT NULL");
        }
    }
}
