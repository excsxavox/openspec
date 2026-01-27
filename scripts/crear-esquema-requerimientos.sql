-- ============================================
-- Script para crear esquema y tablas de Requerimientos (Atención al Cliente)
-- Fecha: 2025-01-XX
-- Usuario: migración
-- ============================================
-- Este script crea:
-- 1. Base de datos RequerimientosDb (si no existe)
-- 2. Esquema AtencionCliente
-- 3. Tabla AtencionCliente.Solicitudes
-- 4. Tabla AtencionCliente.TelefonosContacto
-- 5. Relación FK entre TelefonosContacto y Solicitudes
-- 6. Índices necesarios
-- ============================================

-- Crear base de datos si no existe
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'RequerimientosDb')
BEGIN
    CREATE DATABASE [RequerimientosDb];
    PRINT 'Base de datos RequerimientosDb creada exitosamente';
END
ELSE
BEGIN
    PRINT 'Base de datos RequerimientosDb ya existe';
END
GO

USE [RequerimientosDb];
GO

-- ============================================
-- CREAR ESQUEMA
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'AtencionCliente')
BEGIN
    EXEC('CREATE SCHEMA [AtencionCliente]');
    PRINT 'Esquema AtencionCliente creado exitosamente';
END
ELSE
BEGIN
    PRINT 'Esquema AtencionCliente ya existe';
END
GO

-- ============================================
-- TABLA: AtencionCliente.Solicitudes
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Solicitudes' AND schema_id = SCHEMA_ID('AtencionCliente'))
BEGIN
    CREATE TABLE [AtencionCliente].[Solicitudes] (
        [IdSolicitudes] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        [IdClientes] UNIQUEIDENTIFIER NOT NULL, -- Referencia lógica (sin FK física)
        [IdCatTipoSolicitud] NVARCHAR(100) NOT NULL,
        [IdCatTipoSolicitante] NVARCHAR(100) NOT NULL,
        [NombreSolicitante] NVARCHAR(255) NULL,
        [RelacionConTitular] NVARCHAR(255) NULL,
        [Observacion] NVARCHAR(MAX) NULL,
        [IdCatEstadoSolicitud] NVARCHAR(100) NOT NULL,
        [IdUsuarioAsignado] UNIQUEIDENTIFIER NULL,
        [FechaResolucion] DATETIME NULL,
        [ObservacionResolucion] NVARCHAR(MAX) NULL,
        [Activo] BIT NOT NULL DEFAULT 1,
        [FechaCreacion] DATETIME NOT NULL DEFAULT GETUTCDATE(),
        [FechaModificacion] DATETIME NULL,
        [FechaEliminacion] DATETIME NULL,
        [UsuarioCreacion] NVARCHAR(100) NOT NULL,
        [UsuarioModificacion] NVARCHAR(100) NULL,
        [UsuarioEliminacion] NVARCHAR(100) NULL
    );
    
    PRINT 'Tabla AtencionCliente.Solicitudes creada exitosamente';
END
ELSE
BEGIN
    PRINT 'Tabla AtencionCliente.Solicitudes ya existe';
END
GO

-- ============================================
-- TABLA: AtencionCliente.TelefonosContacto
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'TelefonosContacto' AND schema_id = SCHEMA_ID('AtencionCliente'))
BEGIN
    CREATE TABLE [AtencionCliente].[TelefonosContacto] (
        [IdTelefonosContacto] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        [IdSolicitudes] UNIQUEIDENTIFIER NOT NULL,
        [IdCatTipoContacto] NVARCHAR(100) NOT NULL,
        [CodigoPais] NVARCHAR(10) NOT NULL,
        [NumeroTelefono] NVARCHAR(50) NOT NULL,
        [EsPrincipal] BIT NOT NULL DEFAULT 0,
        [Activo] BIT NOT NULL DEFAULT 1,
        [FechaCreacion] DATETIME NOT NULL DEFAULT GETUTCDATE(),
        [FechaModificacion] DATETIME NULL,
        [FechaEliminacion] DATETIME NULL,
        [UsuarioCreacion] NVARCHAR(100) NOT NULL,
        [UsuarioModificacion] NVARCHAR(100) NULL,
        [UsuarioEliminacion] NVARCHAR(100) NULL,
        
        -- Foreign Key
        CONSTRAINT [FK_TelefonosContacto_Solicitudes] 
            FOREIGN KEY ([IdSolicitudes]) 
            REFERENCES [AtencionCliente].[Solicitudes]([IdSolicitudes])
            ON DELETE CASCADE
            ON UPDATE CASCADE
    );
    
    PRINT 'Tabla AtencionCliente.TelefonosContacto creada exitosamente';
END
ELSE
BEGIN
    PRINT 'Tabla AtencionCliente.TelefonosContacto ya existe';
END
GO

-- ============================================
-- ÍNDICES PARA AtencionCliente.Solicitudes
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Solicitudes_IdClientes' AND object_id = OBJECT_ID('AtencionCliente.Solicitudes'))
BEGIN
    CREATE INDEX [IX_Solicitudes_IdClientes] 
    ON [AtencionCliente].[Solicitudes]([IdClientes]);
    PRINT 'Índice IX_Solicitudes_IdClientes creado exitosamente';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Solicitudes_IdCatEstadoSolicitud' AND object_id = OBJECT_ID('AtencionCliente.Solicitudes'))
BEGIN
    CREATE INDEX [IX_Solicitudes_IdCatEstadoSolicitud] 
    ON [AtencionCliente].[Solicitudes]([IdCatEstadoSolicitud]);
    PRINT 'Índice IX_Solicitudes_IdCatEstadoSolicitud creado exitosamente';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Solicitudes_Activo' AND object_id = OBJECT_ID('AtencionCliente.Solicitudes'))
BEGIN
    CREATE INDEX [IX_Solicitudes_Activo] 
    ON [AtencionCliente].[Solicitudes]([Activo]);
    PRINT 'Índice IX_Solicitudes_Activo creado exitosamente';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Solicitudes_FechaCreacion' AND object_id = OBJECT_ID('AtencionCliente.Solicitudes'))
BEGIN
    CREATE INDEX [IX_Solicitudes_FechaCreacion] 
    ON [AtencionCliente].[Solicitudes]([FechaCreacion]);
    PRINT 'Índice IX_Solicitudes_FechaCreacion creado exitosamente';
END
GO

-- ============================================
-- ÍNDICES PARA AtencionCliente.TelefonosContacto
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_TelefonosContacto_IdSolicitudes' AND object_id = OBJECT_ID('AtencionCliente.TelefonosContacto'))
BEGIN
    CREATE INDEX [IX_TelefonosContacto_IdSolicitudes] 
    ON [AtencionCliente].[TelefonosContacto]([IdSolicitudes]);
    PRINT 'Índice IX_TelefonosContacto_IdSolicitudes creado exitosamente';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_TelefonosContacto_Activo' AND object_id = OBJECT_ID('AtencionCliente.TelefonosContacto'))
BEGIN
    CREATE INDEX [IX_TelefonosContacto_Activo] 
    ON [AtencionCliente].[TelefonosContacto]([Activo]);
    PRINT 'Índice IX_TelefonosContacto_Activo creado exitosamente';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_TelefonosContacto_EsPrincipal' AND object_id = OBJECT_ID('AtencionCliente.TelefonosContacto'))
BEGIN
    CREATE INDEX [IX_TelefonosContacto_EsPrincipal] 
    ON [AtencionCliente].[TelefonosContacto]([EsPrincipal]);
    PRINT 'Índice IX_TelefonosContacto_EsPrincipal creado exitosamente';
END
GO

PRINT '============================================';
PRINT 'Script ejecutado exitosamente';
PRINT 'Esquema: AtencionCliente';
PRINT 'Tablas creadas: Solicitudes, TelefonosContacto';
PRINT '============================================';
GO
