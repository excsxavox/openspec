using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Autenticacion.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class HacerNullableFechaModificacionYUsuarioModificacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Migración vacía intencional: los cambios nullable se aplican solo en el modelo (Fluent API).
            // No se requieren cambios en la base de datos para columnas ya existentes que pasan a aceptar NULL.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Migración vacía: no hay operaciones que revertir.
        }
    }
}
