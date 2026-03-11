-- Inserta el catálogo ASISTENCIAS y sus detalles (servicios exequiales).
-- Esquema: Sistema. Tablas: Catalogo, CatalogoDetalles.

SET NOCOUNT ON;

DECLARE @IdCatalogos UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle8 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle9 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle10 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle11 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle12 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle13 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle14 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle15 UNIQUEIDENTIFIER = NEWID();
DECLARE @IdDetalle16 UNIQUEIDENTIFIER = NEWID();
DECLARE @Fecha DATETIME2 = GETUTCDATE();
DECLARE @UsuarioAuditoria NVARCHAR(100) = N'Sistema';

IF NOT EXISTS (SELECT 1 FROM Sistema.Catalogo WHERE Codigo = N'ASISTENCIAS')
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
        N'ASISTENCIAS',
        N'Servicio Exequial',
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
        (@IdDetalle8, @IdCatalogos, NULL, N'8,9', N'Sala de velación 24 horas, en salas de velación afiliadas a nivel nacional o a domicilio.', 0, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalle9, @IdCatalogos, NULL, N'8,9', N'Traslados a salas de velación y camposanto en auto carrozas, traslados vía aérea o terrestre a nivel nacional.', 1, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalle10, @IdCatalogos, NULL, N'8,9', N'Atención a los asistentes en áreas comunales y cafetería.', 2, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalle11, @IdCatalogos, NULL, N'8,9', N'Trámites legales.', 3, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalle12, @IdCatalogos, NULL, N'8,9', N'Arreglos florales (3), libro de oraciones y condolencias.', 4, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalle13, @IdCatalogos, NULL, N'8,9', N'Cofre metálico.', 5, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalle14, @IdCatalogos, NULL, N'8,9', N'Servicio religioso de acuerdo al culto.', 6, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalle15, @IdCatalogos, NULL, N'8,9', N'Servicio de tanatopraxia.', 7, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL),
        (@IdDetalle16, @IdCatalogos, NULL, N'8,9', N'Nicho por cuatro (4) años en camposantos afiliados a nivel nacional o servicio de cremación incluyendo cenizario.', 8, NULL, NULL, 1, @Fecha, @Fecha, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL);

    COMMIT TRANSACTION;
    SELECT @IdCatalogos AS IdCatalogosInsertado;
END
ELSE
BEGIN
    SELECT IdCatalogos AS IdCatalogosExistente FROM Sistema.Catalogo WHERE Codigo = N'ASISTENCIAS';
END

SET NOCOUNT OFF;
