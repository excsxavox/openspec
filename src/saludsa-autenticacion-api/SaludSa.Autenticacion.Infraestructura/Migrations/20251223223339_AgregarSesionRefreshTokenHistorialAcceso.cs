using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Autenticacion.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarSesionRefreshTokenHistorialAcceso : Migration
    {
        private const string SchemaSeguridad = "seguridad";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Autenticacion");

            migrationBuilder.EnsureSchema(
                name: SchemaSeguridad);

            // Verificar si la tabla EventosAuditoria ya existe antes de crearla
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'EventosAuditoria' AND schema_id = SCHEMA_ID('Autenticacion'))
                BEGIN
                    CREATE TABLE [Autenticacion].[EventosAuditoria] (
                        [Id] uniqueidentifier NOT NULL,
                        [IdUsuario] uniqueidentifier NOT NULL,
                        [TipoEvento] nvarchar(100) NOT NULL,
                        [Descripcion] nvarchar(1000) NOT NULL,
                        [IpAddress] nvarchar(45) NOT NULL,
                        [UserAgent] nvarchar(500) NULL,
                        [DatosAdicionales] nvarchar(2000) NULL,
                        [Timestamp] datetime2 NOT NULL,
                        CONSTRAINT [PK_EventosAuditoria] PRIMARY KEY ([Id])
                    );
                END
            ");

            // Verificar si la tabla IntentosIncorrectos ya existe antes de crearla
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'IntentosIncorrectos' AND schema_id = SCHEMA_ID('Autenticacion'))
                BEGIN
                    CREATE TABLE [Autenticacion].[IntentosIncorrectos] (
                        [Id] uniqueidentifier NOT NULL,
                        [IdUsuario] uniqueidentifier NOT NULL,
                        [Correo] nvarchar(255) NOT NULL,
                        [IpAddress] nvarchar(45) NOT NULL,
                        [UserAgent] nvarchar(500) NULL,
                        [MotivoFallo] nvarchar(500) NOT NULL,
                        [Timestamp] datetime2 NOT NULL,
                        CONSTRAINT [PK_IntentosIncorrectos] PRIMARY KEY ([Id])
                    );
                END
            ");

            // Verificar si la tabla RefreshToken ya existe antes de crearla
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'RefreshToken' AND schema_id = SCHEMA_ID('{SchemaSeguridad}'))
                BEGIN
                    CREATE TABLE [{SchemaSeguridad}].[RefreshToken] (
                        [IdRefreshToken] uniqueidentifier NOT NULL,
                        [IdUsuario] uniqueidentifier NOT NULL,
                        [IdSesion] uniqueidentifier NULL,
                        [TokenHash] nvarchar(64) NOT NULL,
                        [FechaEmision] datetime2 NOT NULL,
                        [FechaExpiracion] datetime2 NOT NULL,
                        [EstaRevocado] bit NOT NULL,
                        [FechaRevocacion] datetime2 NULL,
                        [MotivoRevocacion] nvarchar(100) NULL,
                        [IdTokenPredecesor] uniqueidentifier NULL,
                        [IpOrigen] nvarchar(50) NOT NULL,
                        CONSTRAINT [PK_RefreshToken] PRIMARY KEY ([IdRefreshToken])
                    );
                END
            ");

            // Verificar si la tabla Sesion ya existe antes de crearla
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Sesion' AND schema_id = SCHEMA_ID('{SchemaSeguridad}'))
                BEGIN
                    CREATE TABLE [{SchemaSeguridad}].[Sesion] (
                        [IdSesion] uniqueidentifier NOT NULL,
                        [IdUsuario] uniqueidentifier NOT NULL,
                        [FechaInicio] datetime2 NOT NULL,
                        [FechaUltimaActividad] datetime2 NOT NULL,
                        [FechaExpiracion] datetime2 NOT NULL,
                        [IpOrigen] nvarchar(50) NOT NULL,
                        [UserAgent] nvarchar(500) NOT NULL,
                        [UserAgentHash] nvarchar(64) NOT NULL,
                        [EstaActiva] bit NOT NULL,
                        [MotivoFinalizacion] nvarchar(100) NULL,
                        [FechaFinalizacion] datetime2 NULL,
                        CONSTRAINT [PK_Sesion] PRIMARY KEY ([IdSesion])
                    );
                END
            ");

            // Verificar si la tabla UsuarioHistorialAcceso ya existe antes de crearla
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UsuarioHistorialAcceso' AND schema_id = SCHEMA_ID('{SchemaSeguridad}'))
                BEGIN
                    CREATE TABLE [{SchemaSeguridad}].[UsuarioHistorialAcceso] (
                        [IdHistorialAcceso] uniqueidentifier NOT NULL,
                        [IdUsuario] uniqueidentifier NULL,
                        [TipoEvento] nvarchar(100) NOT NULL,
                        [Descripcion] nvarchar(500) NULL,
                        [IpOrigen] nvarchar(50) NOT NULL,
                        [Pais] nvarchar(100) NULL,
                        [Ciudad] nvarchar(100) NULL,
                        [UserAgent] nvarchar(500) NOT NULL,
                        [UserAgentHash] nvarchar(64) NOT NULL,
                        [FechaEvento] datetime2 NOT NULL,
                        [ResultadoEvento] nvarchar(50) NOT NULL,
                        [NivelRiesgo] nvarchar(20) NOT NULL,
                        [DetallesAdicionales] nvarchar(max) NULL,
                        [CorrelationId] nvarchar(100) NULL,
                        [CodigoRespuesta] int NULL,
                        [TiempoEjecucion] int NULL,
                        CONSTRAINT [PK_UsuarioHistorialAcceso] PRIMARY KEY ([IdHistorialAcceso])
                    );
                END
            ");

            // Crear índices solo si las tablas existen y los índices no existen
            migrationBuilder.Sql($@"
                -- Índices para EventosAuditoria
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'EventosAuditoria' AND schema_id = SCHEMA_ID('Autenticacion'))
                BEGIN
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_EventosAuditoria_IdUsuario' AND object_id = OBJECT_ID('Autenticacion.EventosAuditoria'))
                        CREATE INDEX [IX_EventosAuditoria_IdUsuario] ON [Autenticacion].[EventosAuditoria] ([IdUsuario]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_EventosAuditoria_IdUsuario_Timestamp' AND object_id = OBJECT_ID('Autenticacion.EventosAuditoria'))
                        CREATE INDEX [IX_EventosAuditoria_IdUsuario_Timestamp] ON [Autenticacion].[EventosAuditoria] ([IdUsuario], [Timestamp]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_EventosAuditoria_Timestamp' AND object_id = OBJECT_ID('Autenticacion.EventosAuditoria'))
                        CREATE INDEX [IX_EventosAuditoria_Timestamp] ON [Autenticacion].[EventosAuditoria] ([Timestamp]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_EventosAuditoria_TipoEvento' AND object_id = OBJECT_ID('Autenticacion.EventosAuditoria'))
                        CREATE INDEX [IX_EventosAuditoria_TipoEvento] ON [Autenticacion].[EventosAuditoria] ([TipoEvento]);
                END

                -- Índices para IntentosIncorrectos
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'IntentosIncorrectos' AND schema_id = SCHEMA_ID('Autenticacion'))
                BEGIN
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_IntentosIncorrectos_IdUsuario' AND object_id = OBJECT_ID('Autenticacion.IntentosIncorrectos'))
                        CREATE INDEX [IX_IntentosIncorrectos_IdUsuario] ON [Autenticacion].[IntentosIncorrectos] ([IdUsuario]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_IntentosIncorrectos_IdUsuario_Timestamp' AND object_id = OBJECT_ID('Autenticacion.IntentosIncorrectos'))
                        CREATE INDEX [IX_IntentosIncorrectos_IdUsuario_Timestamp] ON [Autenticacion].[IntentosIncorrectos] ([IdUsuario], [Timestamp]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_IntentosIncorrectos_IpAddress' AND object_id = OBJECT_ID('Autenticacion.IntentosIncorrectos'))
                        CREATE INDEX [IX_IntentosIncorrectos_IpAddress] ON [Autenticacion].[IntentosIncorrectos] ([IpAddress]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_IntentosIncorrectos_Timestamp' AND object_id = OBJECT_ID('Autenticacion.IntentosIncorrectos'))
                        CREATE INDEX [IX_IntentosIncorrectos_Timestamp] ON [Autenticacion].[IntentosIncorrectos] ([Timestamp]);
                END

                -- Índices para RefreshToken
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'RefreshToken' AND schema_id = SCHEMA_ID('{SchemaSeguridad}'))
                BEGIN
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_RefreshToken_IdSesion' AND object_id = OBJECT_ID('{SchemaSeguridad}.RefreshToken'))
                        CREATE INDEX [IX_RefreshToken_IdSesion] ON [{SchemaSeguridad}].[RefreshToken] ([IdSesion]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_RefreshToken_IdUsuario' AND object_id = OBJECT_ID('{SchemaSeguridad}.RefreshToken'))
                        CREATE INDEX [IX_RefreshToken_IdUsuario] ON [{SchemaSeguridad}].[RefreshToken] ([IdUsuario]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_RefreshToken_TokenHash' AND object_id = OBJECT_ID('{SchemaSeguridad}.RefreshToken'))
                        CREATE UNIQUE INDEX [IX_RefreshToken_TokenHash] ON [{SchemaSeguridad}].[RefreshToken] ([TokenHash]);
                END

                -- Índices para Sesion
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Sesion' AND schema_id = SCHEMA_ID('{SchemaSeguridad}'))
                BEGIN
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Sesion_IdUsuario' AND object_id = OBJECT_ID('{SchemaSeguridad}.Sesion'))
                        CREATE INDEX [IX_Sesion_IdUsuario] ON [{SchemaSeguridad}].[Sesion] ([IdUsuario]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Sesion_IdUsuario_EstaActiva' AND object_id = OBJECT_ID('{SchemaSeguridad}.Sesion'))
                        CREATE INDEX [IX_Sesion_IdUsuario_EstaActiva] ON [{SchemaSeguridad}].[Sesion] ([IdUsuario], [EstaActiva]);
                END

                -- Índices para UsuarioHistorialAcceso
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'UsuarioHistorialAcceso' AND schema_id = SCHEMA_ID('{SchemaSeguridad}'))
                BEGIN
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_UsuarioHistorialAcceso_FechaEvento' AND object_id = OBJECT_ID('{SchemaSeguridad}.UsuarioHistorialAcceso'))
                        CREATE INDEX [IX_UsuarioHistorialAcceso_FechaEvento] ON [{SchemaSeguridad}].[UsuarioHistorialAcceso] ([FechaEvento]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_UsuarioHistorialAcceso_IdUsuario' AND object_id = OBJECT_ID('{SchemaSeguridad}.UsuarioHistorialAcceso'))
                        CREATE INDEX [IX_UsuarioHistorialAcceso_IdUsuario] ON [{SchemaSeguridad}].[UsuarioHistorialAcceso] ([IdUsuario]);
                    
                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_UsuarioHistorialAcceso_TipoEvento' AND object_id = OBJECT_ID('{SchemaSeguridad}.UsuarioHistorialAcceso'))
                        CREATE INDEX [IX_UsuarioHistorialAcceso_TipoEvento] ON [{SchemaSeguridad}].[UsuarioHistorialAcceso] ([TipoEvento]);
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventosAuditoria",
                schema: "Autenticacion");

            migrationBuilder.DropTable(
                name: "IntentosIncorrectos",
                schema: "Autenticacion");

            migrationBuilder.DropTable(
                name: "RefreshToken",
                schema: SchemaSeguridad);

            migrationBuilder.DropTable(
                name: "Sesion",
                schema: SchemaSeguridad);

            migrationBuilder.DropTable(
                name: "UsuarioHistorialAcceso",
                schema: SchemaSeguridad);
        }
    }
}
