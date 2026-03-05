-- ============================================================================
-- Script: Permisos del Reporte de Detalle de Pagos (Reportes API)
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Tabla: ComponentesUI (mismo esquema que el resto de reportes)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API
--
-- Rutas cubiertas:
--   POST /api/reportes/v1/detalle-pagos/totales
--   POST /api/reportes/v1/detalle-pagos/consultar
--   POST /api/reportes/v1/detalle-pagos/exportar
--
-- Crea el componente padre REPORTE_DETALLE_PAGOS si no existe (bajo REPORTES_COMERCIALES)
-- e inserta los permisos: TOTALES, CONSULTAR, EXPORTAR.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();
DECLARE @IdReportesComerciales UNIQUEIDENTIFIER;
DECLARE @IdReporteDetallePagos UNIQUEIDENTIFIER;

BEGIN TRAN;

-- Resolver padre REPORTES_COMERCIALES
SELECT @IdReportesComerciales = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTES_COMERCIALES';

IF @IdReportesComerciales IS NULL
BEGIN
    RAISERROR('No existe el componente REPORTES_COMERCIALES. Ejecute antes el script de estructura de menú (restaurar-componentes-ui-completo o similar).', 16, 1);
    ROLLBACK TRAN;
    RETURN;
END;

-- Crear reporte padre REPORTE_DETALLE_PAGOS si no existe
IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DETALLE_PAGOS')
BEGIN
    SET @IdReporteDetallePagos = NEWID();
    INSERT INTO dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES
    (@IdReporteDetallePagos, @IdReportesComerciales, 'REPORTE_DETALLE_PAGOS', 'Reporte Detalle de Pagos', '/reportes/comerciales/detalle-pagos', 'description', 5, 1, 1, @FechaCreacion, @FechaModificacion, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL);
END
ELSE
BEGIN
    SELECT @IdReporteDetallePagos = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DETALLE_PAGOS';
END;

-- 1. Totales (POST /api/reportes/v1/detalle-pagos/totales)
IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DETALLE_PAGOS_TOTALES')
BEGIN
    INSERT INTO dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES
    (NEWID(), @IdReporteDetallePagos, 'REPORTE_DETALLE_PAGOS_TOTALES', 'Totales Detalle de Pagos', NULL, NULL, 1, 1, 1, @FechaCreacion, @FechaModificacion, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL);
END;

-- 2. Consultar (POST /api/reportes/v1/detalle-pagos/consultar)
IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DETALLE_PAGOS_CONSULTAR')
BEGIN
    INSERT INTO dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES
    (NEWID(), @IdReporteDetallePagos, 'REPORTE_DETALLE_PAGOS_CONSULTAR', 'Consultar Detalle de Pagos', NULL, NULL, 2, 1, 1, @FechaCreacion, @FechaModificacion, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL);
END;

-- 3. Exportar (POST /api/reportes/v1/detalle-pagos/exportar)
IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DETALLE_PAGOS_EXPORTAR')
BEGIN
    INSERT INTO dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES
    (NEWID(), @IdReporteDetallePagos, 'REPORTE_DETALLE_PAGOS_EXPORTAR', 'Exportar Detalle de Pagos', NULL, NULL, 3, 1, 1, @FechaCreacion, @FechaModificacion, NULL, @UsuarioAuditoria, @UsuarioAuditoria, NULL);
END;

COMMIT TRAN;

-- Verificación
SELECT
    IdComponenteUI,
    IdComponentePadre,
    CodigoComponente,
    NombreComponente,
    Ruta,
    Orden,
    EsVisible,
    Activo
FROM dbo.ComponentesUI
WHERE CodigoComponente IN ('REPORTE_DETALLE_PAGOS', 'REPORTE_DETALLE_PAGOS_TOTALES', 'REPORTE_DETALLE_PAGOS_CONSULTAR', 'REPORTE_DETALLE_PAGOS_EXPORTAR')
ORDER BY CodigoComponente;
