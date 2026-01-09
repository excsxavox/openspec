-- ============================================
-- SCRIPT COMPLETO PARA APLICAR LA MIGRACIÓN
-- ============================================
-- Este script:
-- 1. Marca las migraciones anteriores como aplicadas
-- 2. Aplica la nueva migración MigracionCatalogoEntidadAuditable
-- ============================================

BEGIN TRANSACTION;

-- ============================================
-- PASO 1: Marcar migraciones anteriores como aplicadas
-- ============================================

-- Marcar migración Inicial como aplicada (si no existe)
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20251219201715_Inicial')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20251219201715_Inicial', '10.0.0');
    PRINT 'Migración 20251219201715_Inicial marcada como aplicada';
END;

-- Marcar migración ActualizarModelo como aplicada (si no existe)
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20251231052644_ActualizarModelo')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20251231052644_ActualizarModelo', '10.0.0');
    PRINT 'Migración 20251231052644_ActualizarModelo marcada como aplicada';
END;

-- ============================================
-- PASO 2: Aplicar nueva migración (solo si no está aplicada)
-- ============================================

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    PRINT 'Iniciando aplicación de migración 20260109145240_MigracionCatalogoEntidadAuditable...';
    
    -- Aquí se ejecutaría el contenido del script migration_only_new.sql
    -- Por favor, ejecuta primero este script y luego el migration_only_new.sql
    -- O ejecuta ambos scripts en secuencia
    
    PRINT 'NOTA: Ejecuta también el archivo migration_only_new.sql después de este script';
END
ELSE
BEGIN
    PRINT 'La migración 20260109145240_MigracionCatalogoEntidadAuditable ya está aplicada';
END;

COMMIT TRANSACTION;

PRINT 'Script completado. Revisa los mensajes anteriores.';

