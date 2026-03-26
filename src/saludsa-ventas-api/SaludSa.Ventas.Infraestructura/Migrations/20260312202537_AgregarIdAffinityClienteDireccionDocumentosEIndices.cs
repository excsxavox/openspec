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
            // IdAffinity puede existir ya en Documentos si se usó EsquemaInicial (lo crea ahí)
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Documentos') AND name = 'IdAffinity')
                    ALTER TABLE [Ventas].[Documentos] ADD [IdAffinity] int NULL;
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.ClienteDireccion') AND name = 'IdAffinity')
                    ALTER TABLE [Clientes].[ClienteDireccion] ADD [IdAffinity] int NULL;
            ");

            // Índices: crear solo si no existen
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Intervinientes_IdAffinity' AND object_id = OBJECT_ID('Clientes.Intervinientes'))
                    CREATE INDEX [IX_Intervinientes_IdAffinity] ON [Clientes].[Intervinientes] ([IdAffinity]) WHERE [IdAffinity] IS NOT NULL;
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Documentos_IdAffinity' AND object_id = OBJECT_ID('Ventas.Documentos'))
                    CREATE INDEX [IX_Documentos_IdAffinity] ON [Ventas].[Documentos] ([IdAffinity]) WHERE [IdAffinity] IS NOT NULL;
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Contactos_IdAffinity' AND object_id = OBJECT_ID('Clientes.Contactos'))
                    CREATE INDEX [IX_Contactos_IdAffinity] ON [Clientes].[Contactos] ([IdAffinity]) WHERE [IdAffinity] IS NOT NULL;
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_IdAffinity' AND object_id = OBJECT_ID('Clientes.Clientes'))
                    CREATE INDEX [IX_Clientes_IdAffinity] ON [Clientes].[Clientes] ([IdAffinity]) WHERE [IdAffinity] IS NOT NULL;
            ");
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ClienteDireccion_IdAffinity' AND object_id = OBJECT_ID('Clientes.ClienteDireccion'))
                    CREATE INDEX [IX_ClienteDireccion_IdAffinity] ON [Clientes].[ClienteDireccion] ([IdAffinity]) WHERE [IdAffinity] IS NOT NULL;
            ");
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
