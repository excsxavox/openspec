using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class VerPending : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Asegurar columna IdVentas (por si alguna migración anterior no la creó en esta BD)
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'IdVentas')
                    ALTER TABLE [Clientes].[Contactos] ADD [IdVentas] uniqueidentifier NULL;
            ");
            // Crear índice solo si no existe (idempotente)
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Contactos_IdVentas' AND object_id = OBJECT_ID('Clientes.Contactos'))
                    CREATE INDEX [IX_Contactos_IdVentas] ON [Clientes].[Contactos] ([IdVentas]);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Contactos_IdVentas' AND object_id = OBJECT_ID('Clientes.Contactos'))
                    DROP INDEX [IX_Contactos_IdVentas] ON [Clientes].[Contactos];
            ");
        }
    }
}
