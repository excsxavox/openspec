-- ============================================
-- Script para limpiar SOLO los esquemas Ventas y Clientes
-- ============================================

USE [DB-ventas-nexsa];
GO

-- ============================================
-- ELIMINAR ESQUEMA VENTAS
-- ============================================
PRINT 'Eliminando esquema Ventas...';

DECLARE @sqlVentas NVARCHAR(MAX) = '';
SELECT @sqlVentas = @sqlVentas + 'DROP TABLE [' + SCHEMA_NAME(schema_id) + '].[' + name + '];' + CHAR(13)
FROM sys.tables
WHERE schema_id = SCHEMA_ID('Ventas');

IF @sqlVentas <> ''
BEGIN
    EXEC sp_executesql @sqlVentas;
    PRINT 'Tablas del esquema Ventas eliminadas.';
END

IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'Ventas')
BEGIN
    DROP SCHEMA [Ventas];
    PRINT 'Esquema Ventas eliminado.';
END
GO

-- ============================================
-- ELIMINAR ESQUEMA CLIENTES
-- ============================================
PRINT 'Eliminando esquema Clientes...';

DECLARE @sqlClientes NVARCHAR(MAX) = '';
SELECT @sqlClientes = @sqlClientes + 'DROP TABLE [' + SCHEMA_NAME(schema_id) + '].[' + name + '];' + CHAR(13)
FROM sys.tables
WHERE schema_id = SCHEMA_ID('Clientes');

IF @sqlClientes <> ''
BEGIN
    EXEC sp_executesql @sqlClientes;
    PRINT 'Tablas del esquema Clientes eliminadas.';
END

IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'Clientes')
BEGIN
    DROP SCHEMA [Clientes];
    PRINT 'Esquema Clientes eliminado.';
END
GO

PRINT 'Limpieza completada.';
GO
