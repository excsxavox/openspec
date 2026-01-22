-- ============================================
-- Script para agregar el campo IdIntervinienteEmpresa a Ventas.Ventas
-- Campo: IdIntervinienteEmpresa (uniqueidentifier NULL)
-- ============================================

USE [DB-ventas-nexsa];
GO

PRINT '============================================';
PRINT 'AGREGANDO CAMPO IdIntervinienteEmpresa A Ventas.Ventas';
PRINT '============================================';
PRINT '';

-- Verificar si el campo ya existe antes de agregarlo
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE object_id = OBJECT_ID('Ventas.Ventas') 
    AND name = 'IdIntervinienteEmpresa'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas]
    ADD [IdIntervinienteEmpresa] uniqueidentifier NULL;
    PRINT '   ✓ Campo IdIntervinienteEmpresa agregado';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo IdIntervinienteEmpresa ya existe';
END
GO

-- Verificar que la columna fue creada correctamente
PRINT '';
PRINT 'Verificando columna creada:';
SELECT 
    c.name AS NombreColumna,
    t.name AS TipoDato,
    CASE 
        WHEN c.is_nullable = 1 THEN 'NULL'
        ELSE 'NOT NULL'
    END AS EsNullable
FROM sys.columns c
INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
WHERE c.object_id = OBJECT_ID('Ventas.Ventas')
AND c.name = 'IdIntervinienteEmpresa';
GO

PRINT '';
PRINT '============================================';
PRINT 'Script ejecutado correctamente.';
PRINT '============================================';
GO
