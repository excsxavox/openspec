-- Inserta el catálogo TIPO_DIGITALIZACION y sus detalles (Digitalizados, Pendientes).
-- Esquema: Sistema. Tablas: Catalogo, CatalogoDetalles.

SET NOCOUNT ON;

DECLARE @IdCatalogos UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle1 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle2 UNIQUEIDENTIFIER = NEWID();
DECLARE @Fecha DATETIME2 = GETUTCDATE();
DECLARE @UsuarioAuditoria NVARCHAR(100) = N'Sistema';

-- Evitar duplicado por código (opcional: quitar si siempre quieres insertar)
IF NOT EXISTS (SELECT 1 FROM Sistema.Catalogo WHERE Codigo = N'TIPO_DIGITALIZACION')
BEGIN
    BEGIN TRANSACTION;
    INSERT INTO Sistema.Catalogo (
        IdCatalogos,
        IdCompanias,
        Codigo,
        Valor,
        Activo,
        FechaCreacion,
        FechaModificacion,
        FechaEliminacion,
        UsuarioCreacion,
        UsuarioModificacion,
        UsuarioEliminacion
    )
    VALUES (
        @IdCatalogos,
        NULL,
        N'TIPO_DIGITALIZACION',
        N'Tipo de digitalización',
        1,
        @Fecha,
        @Fecha,
        NULL,
        @UsuarioAuditoria,
        @UsuarioAuditoria,
        NULL
    );

    INSERT INTO Sistema.CatalogoDetalles (
        IdCatalogoDetalles,
        IdCatalogos,
        IdCatalogoDetallePadre,
        Codigo,
        Valor,
        Orden,
        CodigoAffinity,
        JsonAffinity,
        Activo,
        FechaCreacion,
        FechaModificacion,
        FechaEliminacion,
        UsuarioCreacion,
        UsuarioModificacion,
        UsuarioEliminacion
    )
    VALUES
        (
            @IdDetalle1,
            @IdCatalogos,
            NULL,
            N'DIGITALIZADOS',
            N'Digitalizados',
            0,
            NULL,
            NULL,
            1,
            @Fecha,
            @Fecha,
            NULL,
            @UsuarioAuditoria,
            @UsuarioAuditoria,
            NULL
        ),
        (
            @IdDetalle2,
            @IdCatalogos,
            NULL,
            N'PENDIENTES',
            N'Pendientes',
            1,
            NULL,
            NULL,
            1,
            @Fecha,
            @Fecha,
            NULL,
            @UsuarioAuditoria,
            @UsuarioAuditoria,
            NULL
        );
    COMMIT TRANSACTION;
    SELECT @IdCatalogos AS IdCatalogosInsertado;
END
ELSE
BEGIN
    SELECT IdCatalogos AS IdCatalogosExistente FROM Sistema.Catalogo WHERE Codigo = N'TIPO_DIGITALIZACION';
END

SET NOCOUNT OFF;
