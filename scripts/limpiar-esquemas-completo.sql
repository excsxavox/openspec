-- ============================================
-- Script para limpiar SOLO los esquemas Ventas y Clientes
-- Elimina foreign keys primero
-- ============================================

USE [DB-ventas-nexsa];
GO

-- ============================================
-- ELIMINAR ESQUEMA VENTAS
-- ============================================
PRINT 'Eliminando esquema Ventas...';

-- Eliminar todas las Foreign Keys del esquema Ventas
DECLARE @sqlFK NVARCHAR(MAX) = '';
SELECT @sqlFK = @sqlFK + 'ALTER TABLE [' + SCHEMA_NAME(schema_id) + '].[' + OBJECT_NAME(parent_object_id) + '] DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.foreign_keys
WHERE schema_id = SCHEMA_ID('Ventas') OR SCHEMA_NAME(schema_id) = 'Ventas';

IF @sqlFK <> ''
BEGIN
    EXEC sp_executesql @sqlFK;
    PRINT 'Foreign Keys del esquema Ventas eliminadas.';
END

-- Eliminar todas las tablas del esquema Ventas
DECLARE @sqlVentas NVARCHAR(MAX) = '';
SELECT @sqlVentas = @sqlVentas + 'DROP TABLE [' + SCHEMA_NAME(schema_id) + '].[' + name + '];' + CHAR(13)
FROM sys.tables
WHERE schema_id = SCHEMA_ID('Ventas');

IF @sqlVentas <> ''
BEGIN
    EXEC sp_executesql @sqlVentas;
    PRINT 'Tablas del esquema Ventas eliminadas.';
END

-- Eliminar constraints restantes (defaults, checks, etc.)
DECLARE @sqlConstraints NVARCHAR(MAX) = '';
SELECT @sqlConstraints = @sqlConstraints + 'ALTER TABLE [' + SCHEMA_NAME(schema_id) + '].[' + OBJECT_NAME(parent_object_id) + '] DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.objects
WHERE schema_id = SCHEMA_ID('Ventas') AND type IN ('D', 'C');

IF @sqlConstraints <> ''
BEGIN
    EXEC sp_executesql @sqlConstraints;
    PRINT 'Constraints del esquema Ventas eliminadas.';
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
-- ELIMINAR ESQUEMA CLIENTES
-- ============================================
PRINT 'Eliminando esquema Clientes...';

-- Eliminar todas las Foreign Keys del esquema Clientes
DECLARE @sqlFKClientes NVARCHAR(MAX) = '';
SELECT @sqlFKClientes = @sqlFKClientes + 'ALTER TABLE [' + SCHEMA_NAME(schema_id) + '].[' + OBJECT_NAME(parent_object_id) + '] DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.foreign_keys
WHERE schema_id = SCHEMA_ID('Clientes') OR SCHEMA_NAME(schema_id) = 'Clientes';

IF @sqlFKClientes <> ''
BEGIN
    EXEC sp_executesql @sqlFKClientes;
    PRINT 'Foreign Keys del esquema Clientes eliminadas.';
END

-- Eliminar todas las tablas del esquema Clientes
DECLARE @sqlClientes NVARCHAR(MAX) = '';
SELECT @sqlClientes = @sqlClientes + 'DROP TABLE [' + SCHEMA_NAME(schema_id) + '].[' + name + '];' + CHAR(13)
FROM sys.tables
WHERE schema_id = SCHEMA_ID('Clientes');

IF @sqlClientes <> ''
BEGIN
    EXEC sp_executesql @sqlClientes;
    PRINT 'Tablas del esquema Clientes eliminadas.';
END

-- Eliminar constraints restantes
DECLARE @sqlConstraintsClientes NVARCHAR(MAX) = '';
SELECT @sqlConstraintsClientes = @sqlConstraintsClientes + 'ALTER TABLE [' + SCHEMA_NAME(schema_id) + '].[' + OBJECT_NAME(parent_object_id) + '] DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.objects
WHERE schema_id = SCHEMA_ID('Clientes') AND type IN ('D', 'C');

IF @sqlConstraintsClientes <> ''
BEGIN
    EXEC sp_executesql @sqlConstraintsClientes;
    PRINT 'Constraints del esquema Clientes eliminadas.';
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

PRINT 'Limpieza completada.';
GO
