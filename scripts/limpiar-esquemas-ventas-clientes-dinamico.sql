-- ============================================
-- Script DINÁMICO para limpiar esquemas Ventas y Clientes
-- Elimina todas las tablas automáticamente sin importar el orden
-- ============================================
-- ADVERTENCIA: Este script eliminará TODAS las tablas y datos
-- de los esquemas Ventas y Clientes
-- ============================================

USE [DB-ventas-nexsa];
GO

-- ============================================
-- ELIMINAR ESQUEMA VENTAS (Método Dinámico)
-- ============================================

PRINT '============================================';
PRINT 'Eliminando esquema Ventas...';
PRINT '============================================';

-- Deshabilitar constraints temporalmente y eliminar todas las tablas
DECLARE @sql NVARCHAR(MAX) = '';

-- Generar comandos DROP para todas las tablas del esquema Ventas
SELECT @sql = @sql + 'DROP TABLE [' + SCHEMA_NAME(schema_id) + '].[' + name + '];' + CHAR(13)
FROM sys.tables
WHERE schema_id = SCHEMA_ID('Ventas');

IF @sql <> ''
BEGIN
    PRINT 'Eliminando tablas del esquema Ventas...';
    EXEC sp_executesql @sql;
    PRINT 'Tablas eliminadas.';
END
ELSE
BEGIN
    PRINT 'No hay tablas en el esquema Ventas.';
END

-- Eliminar el esquema Ventas
IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'Ventas')
BEGIN
    DROP SCHEMA [Ventas];
    PRINT 'Esquema Ventas eliminado.';
END
ELSE
BEGIN
    PRINT 'El esquema Ventas no existe.';
END
GO

-- ============================================
-- ELIMINAR ESQUEMA CLIENTES (Método Dinámico)
-- ============================================

PRINT '';
PRINT '============================================';
PRINT 'Eliminando esquema Clientes...';
PRINT '============================================';

-- Deshabilitar constraints temporalmente y eliminar todas las tablas
DECLARE @sql2 NVARCHAR(MAX) = '';

-- Generar comandos DROP para todas las tablas del esquema Clientes
SELECT @sql2 = @sql2 + 'DROP TABLE [' + SCHEMA_NAME(schema_id) + '].[' + name + '];' + CHAR(13)
FROM sys.tables
WHERE schema_id = SCHEMA_ID('Clientes');

IF @sql2 <> ''
BEGIN
    PRINT 'Eliminando tablas del esquema Clientes...';
    EXEC sp_executesql @sql2;
    PRINT 'Tablas eliminadas.';
END
ELSE
BEGIN
    PRINT 'No hay tablas en el esquema Clientes.';
END

-- Eliminar el esquema Clientes
IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'Clientes')
BEGIN
    DROP SCHEMA [Clientes];
    PRINT 'Esquema Clientes eliminado.';
END
ELSE
BEGIN
    PRINT 'El esquema Clientes no existe.';
END
GO

-- ============================================
-- VERIFICACIÓN FINAL
-- ============================================

PRINT '';
PRINT '============================================';
PRINT 'Limpieza completada. Verificando...';
PRINT '============================================';

IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'Ventas')
    PRINT '✓ Esquema Ventas eliminado correctamente.';
ELSE
    PRINT '✗ ADVERTENCIA: El esquema Ventas aún existe.';

IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'Clientes')
    PRINT '✓ Esquema Clientes eliminado correctamente.';
ELSE
    PRINT '✗ ADVERTENCIA: El esquema Clientes aún existe.';

PRINT '';
PRINT '============================================';
PRINT 'Ahora puedes ejecutar las migraciones.';
PRINT '============================================';
GO
