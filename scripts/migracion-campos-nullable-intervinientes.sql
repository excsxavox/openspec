-- ============================================
-- Script de Migración: Campos Nullable en Intervinientes
-- Fecha: 2025-01-XX
-- Descripción:
--   Cambiar los campos NumeroIdentificacion, Nombres y Apellidos
--   de la tabla Clientes.Intervinientes a nullable
--   Esto permite registrar empresas que no tienen estos campos personales
-- ============================================

BEGIN TRANSACTION;

DECLARE @FechaActual DATETIME = GETUTCDATE();
DECLARE @UsuarioMigracion NVARCHAR(100) = 'migración';

PRINT 'Iniciando migración para hacer campos nullable en Clientes.Intervinientes...';

-- ============================================
-- 1. VERIFICAR DATOS EXISTENTES
-- ============================================
PRINT '';
PRINT '1. Verificando datos existentes...';

DECLARE @RegistrosConNulls INT;

SELECT @RegistrosConNulls = COUNT(*)
FROM Clientes.Intervinientes
WHERE NumeroIdentificacion IS NULL 
   OR Nombres IS NULL 
   OR Apellidos IS NULL;

IF @RegistrosConNulls > 0
BEGIN
    PRINT CONCAT('   ⚠ ADVERTENCIA: Se encontraron ', @RegistrosConNulls, ' registros con valores NULL en estos campos.');
    PRINT '   Se recomienda revisar estos registros antes de continuar.';
END
ELSE
BEGIN
    PRINT '   ✓ No se encontraron registros con valores NULL en los campos a modificar.';
END

-- ============================================
-- 2. CAMBIAR NumeroIdentificacion A NULLABLE
-- ============================================
PRINT '';
PRINT '2. Cambiando NumeroIdentificacion a nullable...';

IF EXISTS (SELECT * FROM sys.columns 
           WHERE object_id = OBJECT_ID('Clientes.Intervinientes') 
             AND name = 'NumeroIdentificacion'
             AND is_nullable = 0)
BEGIN
    -- Nota: El índice único IX_Intervinientes_IdCompania_NumeroIdentificacion
    -- permitirá múltiples NULLs (comportamiento estándar de SQL Server)
    -- Solo se aplicará la unicidad cuando NumeroIdentificacion NO sea NULL
    
    ALTER TABLE Clientes.Intervinientes
    ALTER COLUMN NumeroIdentificacion NVARCHAR(50) NULL;
    
    PRINT '   ✓ Campo NumeroIdentificacion cambiado a nullable';
    PRINT '   ℹ Nota: El índice único permitirá múltiples NULLs (comportamiento estándar)';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo NumeroIdentificacion ya es nullable o no existe';
END

-- ============================================
-- 3. CAMBIAR Nombres A NULLABLE
-- ============================================
PRINT '';
PRINT '3. Cambiando Nombres a nullable...';

IF EXISTS (SELECT * FROM sys.columns 
           WHERE object_id = OBJECT_ID('Clientes.Intervinientes') 
             AND name = 'Nombres'
             AND is_nullable = 0)
BEGIN
    ALTER TABLE Clientes.Intervinientes
    ALTER COLUMN Nombres NVARCHAR(200) NULL;
    
    PRINT '   ✓ Campo Nombres cambiado a nullable';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo Nombres ya es nullable o no existe';
END

-- ============================================
-- 4. CAMBIAR Apellidos A NULLABLE
-- ============================================
PRINT '';
PRINT '4. Cambiando Apellidos a nullable...';

IF EXISTS (SELECT * FROM sys.columns 
           WHERE object_id = OBJECT_ID('Clientes.Intervinientes') 
             AND name = 'Apellidos'
             AND is_nullable = 0)
BEGIN
    ALTER TABLE Clientes.Intervinientes
    ALTER COLUMN Apellidos NVARCHAR(200) NULL;
    
    PRINT '   ✓ Campo Apellidos cambiado a nullable';
END
ELSE
BEGIN
    PRINT '   ⚠ Campo Apellidos ya es nullable o no existe';
END

-- ============================================
-- VERIFICACIÓN FINAL
-- ============================================
PRINT '';
PRINT '============================================';
PRINT 'VERIFICACIÓN FINAL';
PRINT '============================================';

-- Verificar NumeroIdentificacion
IF EXISTS (SELECT * FROM sys.columns 
           WHERE object_id = OBJECT_ID('Clientes.Intervinientes') 
             AND name = 'NumeroIdentificacion'
             AND is_nullable = 1)
    PRINT '✓ Campo NumeroIdentificacion es nullable';
ELSE
    PRINT '✗ ERROR: Campo NumeroIdentificacion NO es nullable';

-- Verificar Nombres
IF EXISTS (SELECT * FROM sys.columns 
           WHERE object_id = OBJECT_ID('Clientes.Intervinientes') 
             AND name = 'Nombres'
             AND is_nullable = 1)
    PRINT '✓ Campo Nombres es nullable';
ELSE
    PRINT '✗ ERROR: Campo Nombres NO es nullable';

-- Verificar Apellidos
IF EXISTS (SELECT * FROM sys.columns 
           WHERE object_id = OBJECT_ID('Clientes.Intervinientes') 
             AND name = 'Apellidos'
             AND is_nullable = 1)
    PRINT '✓ Campo Apellidos es nullable';
ELSE
    PRINT '✗ ERROR: Campo Apellidos NO es nullable';

PRINT '';
PRINT '============================================';
PRINT 'Migración completada. Revisar resultados arriba.';
PRINT 'Si todo está correcto, ejecutar COMMIT TRANSACTION;';
PRINT 'Si hay errores, ejecutar ROLLBACK TRANSACTION;';
PRINT '============================================';

-- NOTA: No se hace COMMIT automático para permitir revisión
-- Ejecutar manualmente: COMMIT TRANSACTION; o ROLLBACK TRANSACTION;
