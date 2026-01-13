BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [CATALOGOS].[DETALLES] DROP CONSTRAINT [FK_DETALLES_MAESTROS_IdCatalogoMaestro];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    DROP TABLE [CATALOGOS].[MAESTROS];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [CATALOGOS].[DETALLES] DROP CONSTRAINT [PK_DETALLES];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    DROP INDEX [IX_DetailCatalogs_IdCatalogoMaestro] ON [CATALOGOS].[DETALLES];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    DROP INDEX [IX_DetailCatalogs_IdCatalogoMaestro_Nivel] ON [CATALOGOS].[DETALLES];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CATALOGOS].[DETALLES]') AND [c].[name] = N'IdCatalogoDetalle');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [CATALOGOS].[DETALLES] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [CATALOGOS].[DETALLES] DROP COLUMN [IdCatalogoDetalle];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CATALOGOS].[DETALLES]') AND [c].[name] = N'CodigoDetalle');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [CATALOGOS].[DETALLES] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [CATALOGOS].[DETALLES] DROP COLUMN [CodigoDetalle];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CATALOGOS].[DETALLES]') AND [c].[name] = N'Nivel');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [CATALOGOS].[DETALLES] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [CATALOGOS].[DETALLES] DROP COLUMN [Nivel];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CATALOGOS].[DETALLES]') AND [c].[name] = N'OrdenNivel');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [CATALOGOS].[DETALLES] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [CATALOGOS].[DETALLES] DROP COLUMN [OrdenNivel];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    IF SCHEMA_ID(N'Sistema') IS NULL EXEC(N'CREATE SCHEMA [Sistema];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    EXEC sp_rename N'[CATALOGOS].[DETALLES]', N'CatalogoDetalles', 'OBJECT';
    ALTER SCHEMA [Sistema] TRANSFER [CATALOGOS].[CatalogoDetalles];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    EXEC sp_rename N'[Sistema].[CatalogoDetalles].[OrdenRelacion]', N'Orden', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    EXEC sp_rename N'[Sistema].[CatalogoDetalles].[IdEmpresa]', N'IdCatalogos', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    EXEC sp_rename N'[Sistema].[CatalogoDetalles].[IdCatalogoMaestro]', N'IdCatalogoDetalles', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    EXEC sp_rename N'[Sistema].[CatalogoDetalles].[FechaActualizacion]', N'FechaModificacion', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    EXEC sp_rename N'[Sistema].[CatalogoDetalles].[IX_DetailCatalogs_IdEmpresa]', N'IX_CatalogoDetalles_IdCatalogos', 'INDEX';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Sistema].[CatalogoDetalles]') AND [c].[name] = N'FechaEliminacion');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Sistema].[CatalogoDetalles] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [Sistema].[CatalogoDetalles] ALTER COLUMN [FechaEliminacion] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [Codigo] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [IdCatalogoDetallePadre] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [UsuarioCreacion] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [UsuarioEliminacion] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD [UsuarioModificacion] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD CONSTRAINT [PK_CatalogoDetalles] PRIMARY KEY ([IdCatalogoDetalles]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    CREATE INDEX [IX_CatalogoDetalles_IdPadre] ON [Sistema].[CatalogoDetalles] ([IdCatalogoDetallePadre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    CREATE INDEX [IX_CatalogoDetalles_Orden] ON [Sistema].[CatalogoDetalles] ([Orden]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    CREATE INDEX [IX_Catalogo_IdCompania] ON [Sistema].[Catalogo] ([IdCompanias]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    CREATE UNIQUE INDEX [UK_Catalogo_Codigo] ON [Sistema].[Catalogo] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD CONSTRAINT [FK_CatalogoDetalles_CatalogoDetalles_IdCatalogoDetallePadre] FOREIGN KEY ([IdCatalogoDetallePadre]) REFERENCES [Sistema].[CatalogoDetalles] ([IdCatalogoDetalles]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    ALTER TABLE [Sistema].[CatalogoDetalles] ADD CONSTRAINT [FK_CatalogoDetalles_Catalogo_IdCatalogos] FOREIGN KEY ([IdCatalogos]) REFERENCES [Sistema].[Catalogo] ([IdCatalogos]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260109145240_MigracionCatalogoEntidadAuditable'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260109145240_MigracionCatalogoEntidadAuditable', N'10.0.0');
END;

COMMIT;
GO

