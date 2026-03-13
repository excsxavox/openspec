using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class VerificarPendingChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Índices idempotentes: solo crear/eliminar si no existen/existen (evita error en DB ya actualizadas)
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas' AND object_id = OBJECT_ID('Ventas.Documentos'))
                    DROP INDEX [IX_Documentos_IdVentas] ON [Ventas].[Documentos];
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Intervinientes_Activo_IdCompania' AND object_id = OBJECT_ID('Clientes.Intervinientes'))
                    CREATE INDEX [IX_Intervinientes_Activo_IdCompania] ON [Clientes].[Intervinientes] ([Activo], [IdCompania]);
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas_NumeroCertificado' AND object_id = OBJECT_ID('Ventas.Documentos'))
                    CREATE INDEX [IX_Documentos_IdVentas_NumeroCertificado] ON [Ventas].[Documentos] ([IdVentas], [NumeroCertificado]) WHERE [NumeroCertificado] IS NOT NULL;
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Activo_FechaCreacion' AND object_id = OBJECT_ID('Clientes.Clientes'))
                    CREATE INDEX [IX_Clientes_Activo_FechaCreacion] ON [Clientes].[Clientes] ([Activo], [FechaCreacion] DESC);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Intervinientes_Activo_IdCompania' AND object_id = OBJECT_ID('Clientes.Intervinientes'))
                    DROP INDEX [IX_Intervinientes_Activo_IdCompania] ON [Clientes].[Intervinientes];
            ");
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas_NumeroCertificado' AND object_id = OBJECT_ID('Ventas.Documentos'))
                    DROP INDEX [IX_Documentos_IdVentas_NumeroCertificado] ON [Ventas].[Documentos];
            ");
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Activo_FechaCreacion' AND object_id = OBJECT_ID('Clientes.Clientes'))
                    DROP INDEX [IX_Clientes_Activo_FechaCreacion] ON [Clientes].[Clientes];
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas' AND object_id = OBJECT_ID('Ventas.Documentos'))
                    CREATE INDEX [IX_Documentos_IdVentas] ON [Ventas].[Documentos] ([IdVentas]);
            ");
        }
    }
}
