-- =============================================================
-- SCRIPT DE MIGRACIÓN MANUAL: CATALOGOS.MAESTROS → Sistema.Catalogo
-- =============================================================
-- Este script realiza la migración de forma segura preservando datos
-- Ejecutar en: DB-nexsa-dev
-- Servidor: srdbnexsadev.database.windows.net
-- =============================================================

BEGIN TRANSACTION;

-- Verificar que las tablas origen existen
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'CATALOGOS' AND TABLE_NAME = 'MAESTROS')
BEGIN
    RAISERROR('La tabla CATALOGOS.MAESTROS no existe. Abortando.', 16, 1);
    ROLLBACK TRANSACTION;
    RETURN;
END;

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'CATALOGOS' AND TABLE_NAME = 'DETALLES')
BEGIN
    RAISERROR('La tabla CATALOGOS.DETALLES no existe. Abortando.', 16, 1);
    ROLLBACK TRANSACTION;
    RETURN;
END;

PRINT '1. Eliminando FK existente de DETALLES a MAESTROS...';
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DETALLES_MAESTROS_IdCatalogoMaestro')
BEGIN
    ALTER TABLE [CATALOGOS].[DETALLES] DROP CONSTRAINT [FK_DETALLES_MAESTROS_IdCatalogoMaestro];
    PRINT '   FK eliminada.';
END
ELSE
BEGIN
    PRINT '   FK no existe, continuando...';
END;

PRINT '2. Creando esquema Sistema si no existe...';
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'Sistema')
BEGIN
    EXEC('CREATE SCHEMA Sistema');
    PRINT '   Esquema Sistema creado.';
END
ELSE
BEGIN
    PRINT '   Esquema Sistema ya existe.';
END;

PRINT '3. Creando tabla Sistema.Catalogo...';
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'Sistema' AND TABLE_NAME = 'Catalogo')
BEGIN
    CREATE TABLE [Sistema].[Catalogo] (
        [IdCatalogos] uniqueidentifier NOT NULL,
        [IdCompanias] uniqueidentifier NOT NULL,
        [Codigo] nvarchar(100) NOT NULL,
        [Valor] nvarchar(max) NOT NULL,
        [Activo] bit NOT NULL,
        [FechaCreacion] datetime2 NOT NULL,
        [FechaModificacion] datetime2 NOT NULL,
        [FechaEliminacion] datetime2 NULL,
        [UsuarioCreacion] nvarchar(100) NOT NULL,
        [UsuarioModificacion] nvarchar(100) NOT NULL,
        [UsuarioEliminacion] nvarchar(100) NULL,
        CONSTRAINT [PK_Catalogo] PRIMARY KEY ([IdCatalogos])
    );
    PRINT '   Tabla Sistema.Catalogo creada.';
END
ELSE
BEGIN
    PRINT '   Tabla Sistema.Catalogo ya existe.';
END;

-- GUID por defecto para catálogos del sistema sin compañía
DECLARE @IdCompaniaDefault uniqueidentifier = '00000000-0000-0000-0000-000000000001';

PRINT '4. Migrando datos de CATALOGOS.MAESTROS a Sistema.Catalogo...';
PRINT '   Usando IdCompania por defecto: ' + CAST(@IdCompaniaDefault AS VARCHAR(36));
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos],
    [IdCompanias],
    [Codigo],
    [Valor],
    [Activo],
    [FechaCreacion],
    [FechaModificacion],
    [FechaEliminacion],
    [UsuarioCreacion],
    [UsuarioModificacion],
    [UsuarioEliminacion]
)
SELECT 
    [IdCatalogoMaestro],           -- IdCatalogos
    COALESCE([IdEmpresa], @IdCompaniaDefault), -- IdCompanias (usa default si es NULL)
    [Codigo],                      -- Codigo
    [Valor],                       -- Valor
    [Activo],                      -- Activo
    [FechaCreacion],               -- FechaCreacion
    [FechaActualizacion],          -- FechaModificacion
    CASE WHEN [Activo] = 0 THEN [FechaEliminacion] ELSE NULL END, -- FechaEliminacion
    'migracion',                   -- UsuarioCreacion
    'migracion',                   -- UsuarioModificacion
    CASE WHEN [Activo] = 0 THEN 'migracion' ELSE NULL END -- UsuarioEliminacion
FROM [CATALOGOS].[MAESTROS]
WHERE NOT EXISTS (
    SELECT 1 FROM [Sistema].[Catalogo] WHERE [IdCatalogos] = [CATALOGOS].[MAESTROS].[IdCatalogoMaestro]
);
PRINT '   Datos migrados: ' + CAST(@@ROWCOUNT AS VARCHAR) + ' registros.';

PRINT '5. Eliminando índices obsoletos de DETALLES...';
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DetailCatalogs_IdCatalogoMaestro' AND object_id = OBJECT_ID('[CATALOGOS].[DETALLES]'))
BEGIN
    DROP INDEX [IX_DetailCatalogs_IdCatalogoMaestro] ON [CATALOGOS].[DETALLES];
END;
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DetailCatalogs_IdCatalogoMaestro_Nivel' AND object_id = OBJECT_ID('[CATALOGOS].[DETALLES]'))
BEGIN
    DROP INDEX [IX_DetailCatalogs_IdCatalogoMaestro_Nivel] ON [CATALOGOS].[DETALLES];
END;
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DetailCatalogs_IdEmpresa' AND object_id = OBJECT_ID('[CATALOGOS].[DETALLES]'))
BEGIN
    DROP INDEX [IX_DetailCatalogs_IdEmpresa] ON [CATALOGOS].[DETALLES];
END;
PRINT '   Índices eliminados.';

PRINT '6. Eliminando PK de DETALLES...';
IF EXISTS (SELECT * FROM sys.key_constraints WHERE name = 'PK_DETALLES')
BEGIN
    ALTER TABLE [CATALOGOS].[DETALLES] DROP CONSTRAINT [PK_DETALLES];
    PRINT '   PK_DETALLES eliminada.';
END;

PRINT '7. Eliminando columnas obsoletas de DETALLES...';
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[CATALOGOS].[DETALLES]') AND name = 'CodigoDetalle')
BEGIN
    ALTER TABLE [CATALOGOS].[DETALLES] DROP COLUMN [CodigoDetalle];
END;
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[CATALOGOS].[DETALLES]') AND name = 'Nivel')
BEGIN
    ALTER TABLE [CATALOGOS].[DETALLES] DROP COLUMN [Nivel];
END;
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[CATALOGOS].[DETALLES]') AND name = 'OrdenNivel')
BEGIN
    ALTER TABLE [CATALOGOS].[DETALLES] DROP COLUMN [OrdenNivel];
END;
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[CATALOGOS].[DETALLES]') AND name = 'IdEmpresa')
BEGIN
    ALTER TABLE [CATALOGOS].[DETALLES] DROP COLUMN [IdEmpresa];
END;
PRINT '   Columnas eliminadas.';

PRINT '8. Renombrando tabla DETALLES a CatalogoDetalles...';
-- Primero renombrar columnas
EXEC sp_rename '[CATALOGOS].[DETALLES].[IdCatalogoDetalle]', 'IdCatalogoDetalles', 'COLUMN';
EXEC sp_rename '[CATALOGOS].[DETALLES].[IdCatalogoMaestro]', 'IdCatalogos', 'COLUMN';
EXEC sp_rename '[CATALOGOS].[DETALLES].[OrdenRelacion]', 'Orden', 'COLUMN';
EXEC sp_rename '[CATALOGOS].[DETALLES].[FechaActualizacion]', 'FechaModificacion', 'COLUMN';

-- Ahora transferir tabla al esquema Sistema con nuevo nombre
ALTER SCHEMA Sistema TRANSFER [CATALOGOS].[DETALLES];
EXEC sp_rename 'Sistema.DETALLES', 'CatalogoDetalles';
PRINT '   Tabla renombrada a Sistema.CatalogoDetalles.';

PRINT '9. Alterando columna FechaEliminacion para permitir NULL...';
ALTER TABLE [Sistema].[CatalogoDetalles] ALTER COLUMN [FechaEliminacion] datetime2 NULL;
PRINT '   Columna alterada.';

PRINT '10. Agregando nuevas columnas...';
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Sistema].[CatalogoDetalles]') AND name = 'Codigo')
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [Codigo] nvarchar(100) NOT NULL DEFAULT '';
END;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Sistema].[CatalogoDetalles]') AND name = 'IdCatalogoDetallePadre')
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [IdCatalogoDetallePadre] uniqueidentifier NULL;
END;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Sistema].[CatalogoDetalles]') AND name = 'UsuarioCreacion')
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [UsuarioCreacion] nvarchar(100) NOT NULL DEFAULT 'migracion';
END;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Sistema].[CatalogoDetalles]') AND name = 'UsuarioModificacion')
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [UsuarioModificacion] nvarchar(100) NOT NULL DEFAULT 'migracion';
END;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Sistema].[CatalogoDetalles]') AND name = 'UsuarioEliminacion')
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [UsuarioEliminacion] nvarchar(100) NULL;
END;
PRINT '   Nuevas columnas agregadas.';

PRINT '11. Agregando PK a CatalogoDetalles...';
ALTER TABLE [Sistema].[CatalogoDetalles] ADD CONSTRAINT [PK_CatalogoDetalles] PRIMARY KEY ([IdCatalogoDetalles]);
PRINT '   PK agregada.';

PRINT '12. Creando índices...';
CREATE INDEX [IX_CatalogoDetalles_IdCatalogos] ON [Sistema].[CatalogoDetalles] ([IdCatalogos]);
CREATE INDEX [IX_CatalogoDetalles_IdPadre] ON [Sistema].[CatalogoDetalles] ([IdCatalogoDetallePadre]);
CREATE INDEX [IX_CatalogoDetalles_Orden] ON [Sistema].[CatalogoDetalles] ([Orden]);
CREATE INDEX [IX_Catalogo_IdCompania] ON [Sistema].[Catalogo] ([IdCompanias]);
CREATE UNIQUE INDEX [UK_Catalogo_Codigo] ON [Sistema].[Catalogo] ([Codigo]);
PRINT '   Índices creados.';

PRINT '13. Agregando FKs...';
ALTER TABLE [Sistema].[CatalogoDetalles] ADD CONSTRAINT [FK_CatalogoDetalles_Catalogo_IdCatalogos]
    FOREIGN KEY ([IdCatalogos]) REFERENCES [Sistema].[Catalogo] ([IdCatalogos]) ON DELETE NO ACTION;

ALTER TABLE [Sistema].[CatalogoDetalles] ADD CONSTRAINT [FK_CatalogoDetalles_CatalogoDetalles_IdCatalogoDetallePadre]
    FOREIGN KEY ([IdCatalogoDetallePadre]) REFERENCES [Sistema].[CatalogoDetalles] ([IdCatalogoDetalles]) ON DELETE NO ACTION;
PRINT '   FKs agregadas.';

PRINT '14. Eliminando tabla MAESTROS...';
DROP TABLE [CATALOGOS].[MAESTROS];
PRINT '   Tabla MAESTROS eliminada.';

PRINT '15. Registrando migración en __EFMigrationsHistory...';
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20260109145240_MigracionCatalogoEntidadAuditable')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260109145240_MigracionCatalogoEntidadAuditable', '10.0.0');
    PRINT '   Migración registrada.';
END;

COMMIT TRANSACTION;

PRINT '';
PRINT '=== MIGRACIÓN COMPLETADA EXITOSAMENTE ===';
PRINT '';

-- Verificación final
SELECT 'Sistema.Catalogo' AS Tabla, COUNT(*) AS Registros FROM [Sistema].[Catalogo]
UNION ALL
SELECT 'Sistema.CatalogoDetalles', COUNT(*) FROM [Sistema].[CatalogoDetalles];

