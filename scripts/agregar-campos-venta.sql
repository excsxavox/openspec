-- ============================================
-- Script para agregar campos faltantes a Ventas.Ventas
-- Campos: FechaVenta, CoberturaHasta, CoberturaMesGracia, IdCatPeriodo, AceptacionManejoInformacion
-- ============================================

USE [DB-ventas-nexsa];
GO

PRINT '============================================';
PRINT 'AGREGANDO CAMPOS A Ventas.Ventas';
PRINT '============================================';
PRINT '';

-- Verificar si los campos ya existen antes de agregarlos
-- Campo: FechaVenta
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE object_id = OBJECT_ID('Ventas.Ventas') 
    AND name = 'FechaVenta'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas]
    ADD [FechaVenta] datetime2 NULL;
    PRINT '   ✓ Campo FechaVenta agregado';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo FechaVenta ya existe';
END
GO

-- Campo: CoberturaHasta
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE object_id = OBJECT_ID('Ventas.Ventas') 
    AND name = 'CoberturaHasta'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas]
    ADD [CoberturaHasta] datetime2 NULL;
    PRINT '   ✓ Campo CoberturaHasta agregado';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo CoberturaHasta ya existe';
END
GO

-- Campo: CoberturaMesGracia
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE object_id = OBJECT_ID('Ventas.Ventas') 
    AND name = 'CoberturaMesGracia'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas]
    ADD [CoberturaMesGracia] int NULL;
    PRINT '   ✓ Campo CoberturaMesGracia agregado';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo CoberturaMesGracia ya existe';
END
GO

-- Campo: IdCatPeriodo
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE object_id = OBJECT_ID('Ventas.Ventas') 
    AND name = 'IdCatPeriodo'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas]
    ADD [IdCatPeriodo] nvarchar(100) NULL;
    PRINT '   ✓ Campo IdCatPeriodo agregado';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo IdCatPeriodo ya existe';
END
GO

-- Campo: AceptacionManejoInformacion
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE object_id = OBJECT_ID('Ventas.Ventas') 
    AND name = 'AceptacionManejoInformacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas]
    ADD [AceptacionManejoInformacion] varchar(100) NULL;
    PRINT '   ✓ Campo AceptacionManejoInformacion agregado';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo AceptacionManejoInformacion ya existe';
END
GO

PRINT '';
PRINT '============================================';
PRINT 'PROCESO COMPLETADO';
PRINT '============================================';
GO
