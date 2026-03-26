-- ============================================================================
-- Script: Permiso para Exportar Reporte de Digitalización (Reportes API)
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API
--
-- Ruta cubierta:
--   POST /api/reportes/v1/digitalizacion/exportar
--
-- SoloRequiereAutenticacion=1: cualquier usuario autenticado puede acceder
-- (no requiere asignación a ComponenteUI/Perfil).
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

-- Permiso para POST /api/reportes/v1/digitalizacion/exportar
IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'REPORTES' AND CodigoAccion = 'DIGITALIZACION_EXPORTAR' AND API = '/api/reportes/v1/digitalizacion/exportar')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'REPORTES', 'Reportes', 'DIGITALIZACION_EXPORTAR', 'Exportar Reporte de Digitalización',
        '/api/reportes/v1/digitalizacion/exportar', 'Exporta el reporte de digitalización a Excel',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
    PRINT '✓ Permiso creado: REPORTES.DIGITALIZACION_EXPORTAR';
END
ELSE
BEGIN
    PRINT '⊗ El permiso ya existe: REPORTES.DIGITALIZACION_EXPORTAR';
END;

COMMIT TRAN;

-- Verificación
SELECT
    IdPermiso,
    CodigoRecurso,
    CodigoAccion,
    NombreAccion,
    API,
    SoloRequiereAutenticacion,
    Activo
FROM Permiso
WHERE API = '/api/reportes/v1/digitalizacion/exportar';
