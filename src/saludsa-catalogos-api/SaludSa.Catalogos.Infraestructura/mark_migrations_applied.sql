-- Script para marcar migraciones anteriores como aplicadas
-- Ejecutar este script en la base de datos antes de aplicar la nueva migración

-- Marcar migración Inicial como aplicada (si no existe)
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20251219201715_Inicial')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20251219201715_Inicial', '10.0.0');
END;

-- Marcar migración ActualizarModelo como aplicada (si no existe)
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20251231052644_ActualizarModelo')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20251231052644_ActualizarModelo', '10.0.0');
END;

