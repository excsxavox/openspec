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

-- ============================================================================
-- Permisos (tabla Permiso): el middleware valida por API; sin estos INSERT el 403 persiste.
-- SoloRequiereAutenticacion = 1: cualquier usuario autenticado puede acceder.
-- ============================================================================

IF NOT EXISTS (SELECT 1 FROM dbo.Permiso WHERE CodigoRecurso = 'REPORTES' AND CodigoAccion = 'DETALLE_PAGOS_TOTALES' AND API = '/api/reportes/v1/detalle-pagos/totales')
BEGIN
    INSERT INTO dbo.Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'REPORTES', 'Reportes', 'DETALLE_PAGOS_TOTALES', 'Totales Detalle de Pagos',
        '/api/reportes/v1/detalle-pagos/totales', 'Totales agregados del reporte detalle de pagos',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
    PRINT '✓ Permiso creado: DETALLE_PAGOS_TOTALES';
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Permiso WHERE CodigoRecurso = 'REPORTES' AND CodigoAccion = 'DETALLE_PAGOS_CONSULTAR' AND API = '/api/reportes/v1/detalle-pagos/consultar')
BEGIN
    INSERT INTO dbo.Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'REPORTES', 'Reportes', 'DETALLE_PAGOS_CONSULTAR', 'Consultar Detalle de Pagos',
        '/api/reportes/v1/detalle-pagos/consultar', 'Consulta el reporte detalle de pagos (datos/detalle)',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
    PRINT '✓ Permiso creado: DETALLE_PAGOS_CONSULTAR';
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Permiso WHERE CodigoRecurso = 'REPORTES' AND CodigoAccion = 'DETALLE_PAGOS_EXPORTAR' AND API = '/api/reportes/v1/detalle-pagos/exportar')
BEGIN
    INSERT INTO dbo.Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'REPORTES', 'Reportes', 'DETALLE_PAGOS_EXPORTAR', 'Exportar Detalle de Pagos',
        '/api/reportes/v1/detalle-pagos/exportar', 'Exporta el reporte detalle de pagos a Excel',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
    PRINT '✓ Permiso creado: DETALLE_PAGOS_EXPORTAR';
END;

COMMIT TRAN;

-- Verificación ComponentesUI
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

-- Verificación Permiso (rutas que valida el middleware)
SELECT IdPermiso, CodigoAccion, API, SoloRequiereAutenticacion, Activo
FROM dbo.Permiso
WHERE API LIKE '/api/reportes/v1/detalle-pagos/%'
ORDER BY API;
