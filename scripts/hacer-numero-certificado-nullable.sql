-- ============================================
-- Script para hacer NumeroCertificado nullable en Ventas_Documentos
-- Fecha: 2026-01-12
-- ============================================
-- Este script cambia la columna NumeroCertificado de NOT NULL a NULL
-- El índice único se mantiene (SQL Server permite múltiples NULL en índices únicos)

USE [DB-ventas-nexsa];
GO

BEGIN TRANSACTION;

-- Cambiar columna a nullable
ALTER TABLE [Ventas].[Documentos]
ALTER COLUMN [NumeroCertificado] NVARCHAR(200) NULL;

-- El índice único IX_Documentos_NumeroCertificado se mantiene automáticamente
-- SQL Server permite múltiples valores NULL en índices únicos

COMMIT TRANSACTION;

-- Verificar el cambio
SELECT 
    COLUMN_NAME,
    IS_NULLABLE,
    DATA_TYPE,
    CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = 'Ventas'
  AND TABLE_NAME = 'Documentos'
  AND COLUMN_NAME = 'NumeroCertificado';

GO
