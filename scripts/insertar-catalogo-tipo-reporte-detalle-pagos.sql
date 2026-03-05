-- ============================================================================
-- Script: Catálogo "Tipo de Reporte" - Opciones para Detalle de Pagos
-- ============================================================================
-- Base de datos: Catálogos (la que usa SaludSa.Catalogos.Api - CatalogosDbContext)
-- Esquema: Sistema
-- Tablas: Sistema.Catalogo (maestro), Sistema.CatalogoDetalles (detalles)
--
-- Crea el catálogo maestro "Tipo de Reporte" y dos opciones:
--   1. Detalle de pagos grupales
--   2. Detalle de pago por producto
--
-- Si el catálogo maestro ya existe (mismo Codigo), solo se insertan los
-- detalles que no existan. Ajusta @CodigoMaestroExistente si ya tienes el ID.
-- ============================================================================

SET NOCOUNT ON;

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

-- Código del catálogo maestro (debe ser único en Sistema.Catalogo)
DECLARE @CodigoMaestro NVARCHAR(100) = 'TIPO_REPORTE_DETALLE_PAGOS';
DECLARE @ValorMaestro NVARCHAR(MAX) = 'Tipo de Reporte';

DECLARE @IdCatalogos UNIQUEIDENTIFIER;

BEGIN TRAN;

-- ---------------------------------------------------------------------------
-- 1. Crear el catálogo maestro (si no existe)
-- ---------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM Sistema.Catalogo WHERE Codigo = @CodigoMaestro)
BEGIN
    SET @IdCatalogos = NEWID();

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
        NULL,                          -- IdCompanias: NULL = catálogo global
        @CodigoMaestro,
        @ValorMaestro,
        1,
        @FechaCreacion,
        @FechaModificacion,
        NULL,
        @UsuarioAuditoria,
        @UsuarioAuditoria,
        NULL
    );

    PRINT 'Catálogo maestro creado: ' + @CodigoMaestro + ' (IdCatalogos: ' + CAST(@IdCatalogos AS NVARCHAR(36)) + ')';
END
ELSE
BEGIN
    SELECT @IdCatalogos = IdCatalogos
    FROM Sistema.Catalogo
    WHERE Codigo = @CodigoMaestro;

    PRINT 'Catálogo maestro ya existe. IdCatalogos: ' + CAST(@IdCatalogos AS NVARCHAR(36));
END;

-- ---------------------------------------------------------------------------
-- 2. Insertar detalle: "Detalle de pagos grupales"
-- ---------------------------------------------------------------------------
IF NOT EXISTS (
    SELECT 1 FROM Sistema.CatalogoDetalles
    WHERE IdCatalogos = @IdCatalogos AND Codigo = 'DETALLE_PAGOS_GRUPALES'
)
BEGIN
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
    VALUES (
        NEWID(),
        @IdCatalogos,
        NULL,
        'DETALLE_PAGOS_GRUPALES',
        N'Detalle de pagos grupales',
        0,
        NULL,
        NULL,
        1,
        @FechaCreacion,
        @FechaModificacion,
        NULL,
        @UsuarioAuditoria,
        @UsuarioAuditoria,
        NULL
    );

    PRINT 'Detalle insertado: Detalle de pagos grupales';
END;

-- ---------------------------------------------------------------------------
-- 3. Insertar detalle: "Detalle de pago por producto"
-- ---------------------------------------------------------------------------
IF NOT EXISTS (
    SELECT 1 FROM Sistema.CatalogoDetalles
    WHERE IdCatalogos = @IdCatalogos AND Codigo = 'DETALLE_PAGO_POR_PRODUCTO'
)
BEGIN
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
    VALUES (
        NEWID(),
        @IdCatalogos,
        NULL,
        'DETALLE_PAGO_POR_PRODUCTO',
        N'Detalle de pago por producto',
        1,
        NULL,
        NULL,
        1,
        @FechaCreacion,
        @FechaModificacion,
        NULL,
        @UsuarioAuditoria,
        @UsuarioAuditoria,
        NULL
    );

    PRINT 'Detalle insertado: Detalle de pago por producto';
END;

COMMIT TRAN;

-- ---------------------------------------------------------------------------
-- Verificación
-- ---------------------------------------------------------------------------
SELECT
    c.IdCatalogos,
    c.Codigo AS CodigoMaestro,
    c.Valor AS ValorMaestro,
    cd.IdCatalogoDetalles,
    cd.Codigo AS CodigoDetalle,
    cd.Valor AS ValorDetalle,
    cd.Orden
FROM Sistema.Catalogo c
LEFT JOIN Sistema.CatalogoDetalles cd ON cd.IdCatalogos = c.IdCatalogos AND cd.FechaEliminacion IS NULL
WHERE c.Codigo = @CodigoMaestro
ORDER BY cd.Orden;
