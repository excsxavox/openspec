-- ============================================
-- Script para limpiar esquemas Ventas y Clientes
-- ============================================
-- ADVERTENCIA: Este script eliminará TODAS las tablas y datos
-- de los esquemas Ventas y Clientes
-- ============================================

USE [DB-ventas-nexsa];
GO

-- ============================================
-- ELIMINAR ESQUEMA VENTAS
-- ============================================

-- Eliminar tablas del esquema Ventas (si existen)
IF EXISTS (SELECT * FROM sys.tables WHERE schema_id = SCHEMA_ID('Ventas'))
BEGIN
    PRINT 'Eliminando tablas del esquema Ventas...';
    
    -- Eliminar tablas en orden (respetando foreign keys)
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Documentos' AND schema_id = SCHEMA_ID('Ventas'))
        DROP TABLE [Ventas].[Documentos];
    
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'MetodosPago' AND schema_id = SCHEMA_ID('Ventas'))
        DROP TABLE [Ventas].[MetodosPago];
    
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Inmuebles' AND schema_id = SCHEMA_ID('Ventas'))
        DROP TABLE [Ventas].[Inmuebles];
    
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Ventas' AND schema_id = SCHEMA_ID('Ventas'))
        DROP TABLE [Ventas].[Ventas];
    
    PRINT 'Tablas del esquema Ventas eliminadas.';
END
ELSE
BEGIN
    PRINT 'No existen tablas en el esquema Ventas.';
END

-- Eliminar el esquema Ventas si existe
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

-- Eliminar tablas del esquema Clientes (si existen)
IF EXISTS (SELECT * FROM sys.tables WHERE schema_id = SCHEMA_ID('Clientes'))
BEGIN
    PRINT 'Eliminando tablas del esquema Clientes...';
    
    -- Eliminar tablas en orden (respetando foreign keys)
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Contactos' AND schema_id = SCHEMA_ID('Clientes'))
        DROP TABLE [Clientes].[Contactos];
    
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Clientes' AND schema_id = SCHEMA_ID('Clientes'))
        DROP TABLE [Clientes].[Clientes];
    
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Personas' AND schema_id = SCHEMA_ID('Clientes'))
        DROP TABLE [Clientes].[Personas];
    
    PRINT 'Tablas del esquema Clientes eliminadas.';
END
ELSE
BEGIN
    PRINT 'No existen tablas en el esquema Clientes.';
END

-- Eliminar el esquema Clientes si existe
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

-- Verificar que los esquemas fueron eliminados
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'Ventas')
    PRINT '✓ Esquema Ventas eliminado correctamente.';
ELSE
    PRINT '✗ ADVERTENCIA: El esquema Ventas aún existe.';

IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'Clientes')
    PRINT '✓ Esquema Clientes eliminado correctamente.';
ELSE
    PRINT '✗ ADVERTENCIA: El esquema Clientes aún existe.';

PRINT '';
PRINT 'Ahora puedes ejecutar las migraciones.';
GO
