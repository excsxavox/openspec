-- ============================================
-- Script para agregar el campo DetalleEstructura a Ventas.Inmuebles
-- Campo: DetalleEstructura (nvarchar(max) NULL)
-- ============================================

USE [DB-ventas-nexsa];
GO

PRINT '============================================';
PRINT 'AGREGANDO CAMPO DetalleEstructura A Ventas.Inmuebles';
PRINT '============================================';
PRINT '';

-- Verificar si el campo ya existe antes de agregarlo
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE object_id = OBJECT_ID('Ventas.Inmuebles') 
    AND name = 'DetalleEstructura'
)
BEGIN
    ALTER TABLE [Ventas].[Inmuebles]
    ADD [DetalleEstructura] nvarchar(max) NULL;
    PRINT '   ✓ Campo DetalleEstructura agregado';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo DetalleEstructura ya existe';
END
GO

-- Verificar que la columna fue creada correctamente
PRINT '';
PRINT 'Verificando columna creada:';
SELECT 
    c.name AS NombreColumna,
    t.name AS TipoDato,
    CASE 
        WHEN t.name = 'nvarchar' AND c.max_length = -1 THEN 'max'
        ELSE CAST(c.max_length AS varchar(10))
    END AS LongitudMaxima,
    CASE 
        WHEN c.is_nullable = 1 THEN 'NULL'
        ELSE 'NOT NULL'
    END AS EsNullable
FROM sys.columns c
INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
WHERE c.object_id = OBJECT_ID('Ventas.Inmuebles')
AND c.name = 'DetalleEstructura';
GO

PRINT '';
PRINT '============================================';
PRINT 'Script ejecutado correctamente.';
PRINT '============================================';
GO
