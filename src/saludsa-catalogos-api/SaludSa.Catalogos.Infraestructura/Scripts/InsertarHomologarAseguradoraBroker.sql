-- Inserta los catálogos HOMOLOGAR_ASEGURADORA y HOMOLOGAR_BROKER y sus detalles.
-- En cada detalle: Codigo = id aseguradora/broker, Valor = sponsor.
-- Esquema: Sistema. Tablas: Catalogo, CatalogoDetalles.

SET NOCOUNT ON;

DECLARE @IdCatalogoAseguradora UNIQUEIDENTIFIER = NEWID();
DECLARE @IdCatalogoBroker UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalleA1 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalleA2 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalleA3 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalleB1 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalleB2 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalleB3 UNIQUEIDENTIFIER = NEWID();
DECLARE @Fecha DATETIME2 = GETUTCDATE();
DECLARE @UsuarioAuditoria NVARCHAR(100) = N'Sistema';

-- Catálogo HOMOLOGAR_ASEGURADORA + detalles
IF NOT EXISTS (SELECT 1 FROM Sistema.Catalogo WHERE Codigo = N'HOMOLOGAR_ASEGURADORA')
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
        @IdCatalogoAseguradora,
        NULL,
        N'HOMOLOGAR_ASEGURADORA',
        N'Homologación Aseguradora con Sponsor (Codigo=Id Aseguradora, Valor=Sponsor)',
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
        (@IdDetalleA1, @IdCatalogoAseguradora, NULL, N'1', N'9', 0, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalleA2, @IdCatalogoAseguradora, NULL, N'2', N'10', 1, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalleA3, @IdCatalogoAseguradora, NULL, N'3', N'11', 2, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL);

    COMMIT TRANSACTION;
    SELECT @IdCatalogoAseguradora AS IdCatalogosInsertado_HOMOLOGAR_ASEGURADORA;
END
ELSE
BEGIN
    SELECT IdCatalogos AS IdCatalogosExistente_HOMOLOGAR_ASEGURADORA FROM Sistema.Catalogo WHERE Codigo = N'HOMOLOGAR_ASEGURADORA';
END

-- Catálogo HOMOLOGAR_BROKER + detalles
IF NOT EXISTS (SELECT 1 FROM Sistema.Catalogo WHERE Codigo = N'HOMOLOGAR_BROKER')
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
        @IdCatalogoBroker,
        NULL,
        N'HOMOLOGAR_BROKER',
        N'Homologación Broker con Sponsor (Codigo=Id Broker, Valor=Sponsor)',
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
        (@IdDetalleB1, @IdCatalogoBroker, NULL, N'1', N'9', 0, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalleB2, @IdCatalogoBroker, NULL, N'2', N'10', 1, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalleB3, @IdCatalogoBroker, NULL, N'3', N'11', 2, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL);

    COMMIT TRANSACTION;
    SELECT @IdCatalogoBroker AS IdCatalogosInsertado_HOMOLOGAR_BROKER;
END
ELSE
BEGIN
    SELECT IdCatalogos AS IdCatalogosExistente_HOMOLOGAR_BROKER FROM Sistema.Catalogo WHERE Codigo = N'HOMOLOGAR_BROKER';
END

SET NOCOUNT OFF;
