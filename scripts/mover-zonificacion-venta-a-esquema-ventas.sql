-- ============================================
-- Script para mover ZonificacionVenta de dbo a Ventas
-- ============================================

USE [DB-ventas-nexsa];
GO

PRINT '============================================';
PRINT 'MOVIENDO ZonificacionVenta DE dbo A Ventas';
PRINT '============================================';
PRINT '';

-- Verificar si la tabla existe en dbo
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'ZonificacionVenta' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    PRINT 'PASO 1: Tabla dbo.ZonificacionVenta encontrada';
    
    -- Verificar si ya existe en el esquema Ventas
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'ZonificacionVenta' AND schema_id = SCHEMA_ID('Ventas'))
    BEGIN
        PRINT '   ⚠ La tabla Ventas.ZonificacionVenta ya existe';
        PRINT '   ⚠ Se eliminará dbo.ZonificacionVenta sin migrar datos';
        PRINT '   ⚠ Si necesitas migrar datos, hazlo manualmente antes de ejecutar este script';
        
        -- Eliminar tabla de dbo
        DROP TABLE [dbo].[ZonificacionVenta];
        PRINT '   ✓ Tabla dbo.ZonificacionVenta eliminada';
    END
    ELSE
    BEGIN
        PRINT 'PASO 2: Creando tabla en esquema Ventas...';
        
        -- Crear tabla en esquema Ventas con la misma estructura
        CREATE TABLE [Ventas].[ZonificacionVenta] (
            [IdZonificacionVenta] uniqueidentifier NOT NULL,
            [IdLugar] uniqueidentifier NOT NULL,
            [IdUsuario] uniqueidentifier NOT NULL,
            [Activo] bit NOT NULL,
            [FechaCreacion] datetime2 NOT NULL,
            [FechaModificacion] datetime2 NOT NULL,
            [FechaEliminacion] datetime2 NULL,
            [UsuarioCreacion] nvarchar(100) NOT NULL,
            [UsuarioModificacion] nvarchar(100) NOT NULL,
            [UsuarioEliminacion] nvarchar(100) NULL,
            [IdCompania] uniqueidentifier NOT NULL,
            CONSTRAINT [PK_ZonificacionVenta] PRIMARY KEY ([IdZonificacionVenta])
        );
        PRINT '   ✓ Tabla Ventas.ZonificacionVenta creada';
        
        PRINT 'PASO 3: Creando índices...';
        
        -- Crear índices
        CREATE INDEX [IX_ZonificacionVenta_Activo] ON [Ventas].[ZonificacionVenta] ([Activo]);
        CREATE INDEX [IX_ZonificacionVenta_IdCompania] ON [Ventas].[ZonificacionVenta] ([IdCompania]);
        CREATE INDEX [IX_ZonificacionVenta_IdLugar] ON [Ventas].[ZonificacionVenta] ([IdLugar]);
        CREATE INDEX [IX_ZonificacionVenta_IdUsuario] ON [Ventas].[ZonificacionVenta] ([IdUsuario]);
        PRINT '   ✓ Índices creados';
        
        PRINT 'PASO 4: Migrando datos de dbo.ZonificacionVenta a Ventas.ZonificacionVenta...';
        
        -- Migrar datos
        DECLARE @registrosMigrados INT;
        INSERT INTO [Ventas].[ZonificacionVenta] 
        SELECT * FROM [dbo].[ZonificacionVenta];
        
        SET @registrosMigrados = @@ROWCOUNT;
        PRINT '   ✓ ' + CAST(@registrosMigrados AS VARCHAR) + ' registro(s) migrado(s)';
        
        PRINT 'PASO 5: Eliminando tabla antigua de dbo...';
        
        -- Eliminar tabla antigua de dbo
        DROP TABLE [dbo].[ZonificacionVenta];
        PRINT '   ✓ Tabla dbo.ZonificacionVenta eliminada';
    END
END
ELSE
BEGIN
    PRINT '   ⚠ La tabla dbo.ZonificacionVenta no existe';
    
    -- Verificar si ya existe en Ventas
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'ZonificacionVenta' AND schema_id = SCHEMA_ID('Ventas'))
    BEGIN
        PRINT '   ✓ La tabla Ventas.ZonificacionVenta ya existe - No se requiere acción';
    END
    ELSE
    BEGIN
        PRINT 'PASO 1: Creando tabla en esquema Ventas (no existía en ningún esquema)...';
        
        -- Crear tabla en esquema Ventas
        CREATE TABLE [Ventas].[ZonificacionVenta] (
            [IdZonificacionVenta] uniqueidentifier NOT NULL,
            [IdLugar] uniqueidentifier NOT NULL,
            [IdUsuario] uniqueidentifier NOT NULL,
            [Activo] bit NOT NULL,
            [FechaCreacion] datetime2 NOT NULL,
            [FechaModificacion] datetime2 NOT NULL,
            [FechaEliminacion] datetime2 NULL,
            [UsuarioCreacion] nvarchar(100) NOT NULL,
            [UsuarioModificacion] nvarchar(100) NOT NULL,
            [UsuarioEliminacion] nvarchar(100) NULL,
            [IdCompania] uniqueidentifier NOT NULL,
            CONSTRAINT [PK_ZonificacionVenta] PRIMARY KEY ([IdZonificacionVenta])
        );
        PRINT '   ✓ Tabla Ventas.ZonificacionVenta creada';
        
        -- Crear índices
        CREATE INDEX [IX_ZonificacionVenta_Activo] ON [Ventas].[ZonificacionVenta] ([Activo]);
        CREATE INDEX [IX_ZonificacionVenta_IdCompania] ON [Ventas].[ZonificacionVenta] ([IdCompania]);
        CREATE INDEX [IX_ZonificacionVenta_IdLugar] ON [Ventas].[ZonificacionVenta] ([IdLugar]);
        CREATE INDEX [IX_ZonificacionVenta_IdUsuario] ON [Ventas].[ZonificacionVenta] ([IdUsuario]);
        PRINT '   ✓ Índices creados';
    END
END
GO

PRINT '';
PRINT '============================================';
PRINT 'PROCESO COMPLETADO';
PRINT '============================================';
GO
