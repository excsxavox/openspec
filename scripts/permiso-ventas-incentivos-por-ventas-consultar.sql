-- ============================================================================
-- Script: Permisos POST incentivos por ventas (Ventas API v1)
-- ============================================================================
-- Base de datos: Menu API (tabla Permiso; la que usa AutorizacionPermisosMiddleware).
-- Ejecutar en SSMS conectado a la BD del Menu API.
--
-- Rutas cubiertas:
--   POST /api/ventas/v1/incentivos-por-ventas/consultar
--   POST /api/ventas/v1/incentivos-por-ventas/consultar-total
--
-- Si el navegador o Postman devuelve 403 con detalle PERMISO_DENEGADO y mensaje
-- a una de estas rutas, ejecute este script.
--
-- SoloRequiereAutenticacion = 1: cualquier usuario autenticado puede acceder.
-- Para restringir por perfil, ponga 0 y asigne vía ComponenteUiPermiso.
--
-- Tras insertar: invalidar caché de permisos o cerrar sesión según despliegue.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = N'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

-- ---------------------------------------------------------------------------
-- 1) consultar (tabla ciudad/departamento + filas)
-- ---------------------------------------------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM Permiso
    WHERE CodigoRecurso = N'VENTAS'
      AND CodigoAccion = N'INCENTIVOS_POR_VENTAS_CONSULTAR'
      AND API = N'/api/ventas/v1/incentivos-por-ventas/consultar'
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
        N'INCENTIVOS_POR_VENTAS_CONSULTAR',
        N'Consultar incentivos por ventas (tabla por periodo)',
        N'/api/ventas/v1/incentivos-por-ventas/consultar',
        N'POST consulta incentivos por ventas (precarga sin CUB, zonificación)',
        1,
        1,
        @FechaCreacion,
        @FechaModificacion,
        @UsuarioAuditoria,
        @UsuarioAuditoria
    );
    PRINT N'Permiso insertado: INCENTIVOS_POR_VENTAS_CONSULTAR';
END
ELSE
    PRINT N'Ya existe: INCENTIVOS_POR_VENTAS_CONSULTAR';

-- ---------------------------------------------------------------------------
-- 2) consultar-total (fila TOTALES)
-- ---------------------------------------------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM Permiso
    WHERE CodigoRecurso = N'VENTAS'
      AND CodigoAccion = N'INCENTIVOS_POR_VENTAS_CONSULTAR_TOTAL'
      AND API = N'/api/ventas/v1/incentivos-por-ventas/consultar-total'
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
        N'INCENTIVOS_POR_VENTAS_CONSULTAR_TOTAL',
        N'Consultar totales incentivos por ventas',
        N'/api/ventas/v1/incentivos-por-ventas/consultar-total',
        N'POST totales agregados incentivos por ventas (fila TOTALES)',
        1,
        1,
        @FechaCreacion,
        @FechaModificacion,
        @UsuarioAuditoria,
        @UsuarioAuditoria
    );
    PRINT N'Permiso insertado: INCENTIVOS_POR_VENTAS_CONSULTAR_TOTAL';
END
ELSE
    PRINT N'Ya existe: INCENTIVOS_POR_VENTAS_CONSULTAR_TOTAL';

COMMIT TRAN;

SELECT IdPermiso, CodigoAccion, API, SoloRequiereAutenticacion, Activo
FROM Permiso
WHERE API IN (
    N'/api/ventas/v1/incentivos-por-ventas/consultar',
    N'/api/ventas/v1/incentivos-por-ventas/consultar-total'
)
ORDER BY API;
