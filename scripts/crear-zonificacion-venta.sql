-- ============================================
-- Script para crear tabla ZonificacionVenta en esquema Ventas
-- ============================================

USE [DB-ventas-nexsa];
GO

PRINT '============================================';
PRINT 'CREANDO TABLA Ventas.ZonificacionVenta';
PRINT '============================================';
PRINT '';

-- Verificar si la tabla ya existe
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'ZonificacionVenta' AND schema_id = SCHEMA_ID('Ventas'))
BEGIN
    PRINT '   ⚠ La tabla Ventas.ZonificacionVenta ya existe';
    PRINT '   ⚠ Si deseas recrearla, elimínala primero';
END
ELSE
BEGIN
    PRINT 'PASO 1: Creando tabla Ventas.ZonificacionVenta...';
    
    -- Crear tabla en esquema Ventas
    CREATE TABLE [Ventas].[ZonificacionVenta] (
        [IdZonificacionVenta] uniqueidentifier NOT NULL,
        [IdLugar] uniqueidentifier NOT NULL,
        [IdUsuario] uniqueidentifier NOT NULL,
        [Activo] bit NOT NULL DEFAULT 1,
        [FechaCreacion] datetime2 NOT NULL,
        [FechaModificacion] datetime2 NOT NULL,
        [FechaEliminacion] datetime2 NULL,
        [UsuarioCreacion] nvarchar(100) NOT NULL,
        [UsuarioModificacion] nvarchar(100) NULL,
        [UsuarioEliminacion] nvarchar(100) NULL,
        [IdCompania] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ZonificacionVenta] PRIMARY KEY ([IdZonificacionVenta])
    );
    PRINT '   ✓ Tabla Ventas.ZonificacionVenta creada';
    
    PRINT '';
    PRINT 'PASO 2: Creando índices...';
    
    -- Crear índices
    CREATE INDEX [IX_ZonificacionVenta_Activo] 
        ON [Ventas].[ZonificacionVenta] ([Activo]);
    PRINT '   ✓ Índice IX_ZonificacionVenta_Activo creado';
    
    CREATE INDEX [IX_ZonificacionVenta_IdCompania] 
        ON [Ventas].[ZonificacionVenta] ([IdCompania]);
    PRINT '   ✓ Índice IX_ZonificacionVenta_IdCompania creado';
    
    CREATE INDEX [IX_ZonificacionVenta_IdLugar] 
        ON [Ventas].[ZonificacionVenta] ([IdLugar]);
    PRINT '   ✓ Índice IX_ZonificacionVenta_IdLugar creado';
    
    CREATE INDEX [IX_ZonificacionVenta_IdUsuario] 
        ON [Ventas].[ZonificacionVenta] ([IdUsuario]);
    PRINT '   ✓ Índice IX_ZonificacionVenta_IdUsuario creado';
    
    PRINT '';
    PRINT '============================================';
    PRINT 'PROCESO COMPLETADO';
    PRINT '============================================';
END
GO
