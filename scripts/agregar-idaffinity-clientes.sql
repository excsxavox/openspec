-- ============================================
-- Script SQL para agregar campo IdAffinity a Clientes.Clientes
-- Fecha: 2026-01-29
-- Descripción: Agrega el campo IdAffinity (nullable) a la tabla Clientes.Clientes
-- ============================================

USE [DB-ventas-nexsa];
GO

-- Verificar si el campo ya existe antes de agregarlo
IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID('Clientes.Clientes') 
    AND name = 'IdAffinity'
)
BEGIN
    -- Agregar campo IdAffinity como uniqueidentifier nullable
    ALTER TABLE [Clientes].[Clientes]
    ADD [IdAffinity] uniqueidentifier NULL;
    
    PRINT 'Campo IdAffinity agregado exitosamente a Clientes.Clientes';
END
ELSE
BEGIN
    PRINT 'El campo IdAffinity ya existe en Clientes.Clientes';
END
GO

PRINT '';
PRINT '============================================';
PRINT 'Migración completada.';
PRINT '============================================';
GO
