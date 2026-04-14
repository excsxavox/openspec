-- ============================================================================
-- Script: Permisos POST incentivo-mis-ventas (consultar)
-- ============================================================================
-- Base de datos: Menu API (SaludSa.Menu.Api).
-- Ruta:
--   POST /api/ventas/v1/incentivo-mis-ventas/consultar
--
-- SoloRequiereAutenticacion = 1: cualquier usuario autenticado puede acceder.
-- Para restringir por perfil, usar 0 y asignar vía ComponenteUiPermiso.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = N'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

IF NOT EXISTS (
    SELECT 1
    FROM Permiso
    WHERE CodigoRecurso = N'VENTAS'
      AND CodigoAccion = N'INCENTIVO_MIS_VENTAS_CONSULTAR'
      AND API = N'/api/ventas/v1/incentivo-mis-ventas/consultar'
)
BEGIN
    INSERT INTO Permiso (
        IdPermiso,
        CodigoRecurso,
        NombreRecurso,
        CodigoAccion,
        NombreAccion,
        API,
        DescripcionPermiso,
        SoloRequiereAutenticacion,
        Activo,
        FechaCreacion,
        FechaModificacion,
        UsuarioCreacion,
        UsuarioModificacion
    )
    VALUES (
        NEWID(),
        N'VENTAS',
        N'Ventas',
        N'INCENTIVO_MIS_VENTAS_CONSULTAR',
        N'Consultar incentivos mis ventas (tabla)',
        N'/api/ventas/v1/incentivo-mis-ventas/consultar',
        N'POST consulta incentivos del ejecutivo autenticado (mismos filtros que incentivos-por-ventas)',
        1,
        1,
        @FechaCreacion,
        @FechaModificacion,
        @UsuarioAuditoria,
        @UsuarioAuditoria
    );
    PRINT N'Permiso insertado: INCENTIVO_MIS_VENTAS_CONSULTAR';
END
ELSE
BEGIN
    PRINT N'El permiso ya existe: INCENTIVO_MIS_VENTAS_CONSULTAR';
END;

COMMIT TRAN;

SELECT IdPermiso, CodigoAccion, API, SoloRequiereAutenticacion, Activo
FROM Permiso
WHERE API = N'/api/ventas/v1/incentivo-mis-ventas/consultar';
