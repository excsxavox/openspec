using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class CrearTablaClienteDireccion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Crear tabla ClienteDireccion solo si no existe
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ClienteDireccion' AND schema_id = SCHEMA_ID('Clientes'))
                BEGIN
                    CREATE TABLE [Clientes].[ClienteDireccion] (
                        [IdClienteDireccion] uniqueidentifier NOT NULL,
                        [IdClientes] uniqueidentifier NOT NULL,
                        [IdCatTipoDireccion] nvarchar(100) NOT NULL,
                        [CallePrincipal] nvarchar(500) NOT NULL,
                        [CalleSecundaria] nvarchar(500) NULL,
                        [NumeroCasa] nvarchar(50) NOT NULL,
                        [Sector] nvarchar(200) NOT NULL,
                        [Referencia] nvarchar(500) NULL,
                        [Activo] bit NOT NULL DEFAULT 1,
                        [FechaCreacion] datetime2 NOT NULL,
                        [FechaModificacion] datetime2 NULL,
                        [FechaEliminacion] datetime2 NULL,
                        [UsuarioCreacion] nvarchar(100) NOT NULL,
                        [UsuarioModificacion] nvarchar(100) NULL,
                        [UsuarioEliminacion] nvarchar(100) NULL,
                        CONSTRAINT [PK_ClienteDireccion] PRIMARY KEY ([IdClienteDireccion])
                    );

                    -- Crear índice en IdClientes
                    CREATE INDEX [IX_ClienteDireccion_IdClientes] 
                    ON [Clientes].[ClienteDireccion] ([IdClientes]);

                    -- Crear foreign key a Clientes.Clientes
                    ALTER TABLE [Clientes].[ClienteDireccion]
                    ADD CONSTRAINT [FK_ClienteDireccion_Clientes_IdClientes]
                    FOREIGN KEY ([IdClientes])
                    REFERENCES [Clientes].[Clientes] ([IdClientes])
                    ON DELETE NO ACTION;
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Eliminar foreign key si existe
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_ClienteDireccion_Clientes_IdClientes')
                    ALTER TABLE [Clientes].[ClienteDireccion] DROP CONSTRAINT [FK_ClienteDireccion_Clientes_IdClientes];
            ");

            // Eliminar índice si existe
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ClienteDireccion_IdClientes' AND object_id = OBJECT_ID('Clientes.ClienteDireccion'))
                    DROP INDEX [IX_ClienteDireccion_IdClientes] ON [Clientes].[ClienteDireccion];
            ");

            // Eliminar tabla si existe
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'ClienteDireccion' AND schema_id = SCHEMA_ID('Clientes'))
                    DROP TABLE [Clientes].[ClienteDireccion];
            ");
        }
    }
}
