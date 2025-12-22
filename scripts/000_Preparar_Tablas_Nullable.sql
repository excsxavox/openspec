-- ============================================================================
-- Script: Preparar tablas para permitir IdEmpresa NULL (temporal)
-- Descripción: Modifica las tablas MAESTROS y DETALLES para permitir NULL en IdEmpresa
-- Fecha: 2025-12-19
-- ============================================================================

USE [DB-nexsa-dev]
GO

PRINT '============================================================================';
PRINT 'MODIFICANDO TABLAS PARA PERMITIR IdEmpresa NULL';
PRINT '============================================================================';
PRINT '';

-- Hacer IdEmpresa nullable en MAESTROS
ALTER TABLE CATALOGOS.MAESTROS
ALTER COLUMN IdEmpresa UNIQUEIDENTIFIER NULL;

PRINT '✅ Tabla CATALOGOS.MAESTROS modificada - IdEmpresa ahora permite NULL';

-- Hacer IdEmpresa nullable en DETALLES
ALTER TABLE CATALOGOS.DETALLES
ALTER COLUMN IdEmpresa UNIQUEIDENTIFIER NULL;

PRINT '✅ Tabla CATALOGOS.DETALLES modificada - IdEmpresa ahora permite NULL';
PRINT '';
PRINT '============================================================================';
PRINT '✅ TABLAS PREPARADAS CORRECTAMENTE';
PRINT '============================================================================';
PRINT '';
PRINT '⚠️  NOTA: IdEmpresa es ahora nullable TEMPORALMENTE.';
PRINT '   Recuerda actualizar los registros con el company_id real cuando lo tengas.';
PRINT '';

GO

