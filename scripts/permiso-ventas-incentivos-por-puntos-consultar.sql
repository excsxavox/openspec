-- ============================================================================
-- Script: Permiso POST /api/ventas/v1/incentivos-por-puntos/consultar
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API.
--
-- Ruta cubierta:
--   POST /api/ventas/v1/incentivos-por-puntos/consultar
--
-- Si recibes 403 PERMISO_DENEGADO con mensaje a esa ruta, ejecuta este script.
-- (consultar-total es otra ruta; puede tener otro permiso ya cargado en BD.)
--
-- SoloRequiereAutenticacion = 1: cualquier usuario autenticado puede acceder
-- (no requiere asignación explícita en ComponenteUiPermiso).
-- Si deben restringir por perfil, ponga 0 y asigne el permiso al ComponenteUI
-- correspondiente vía ComponenteUiPermiso (como otros reportes de ventas).
--
-- Tras insertar: puede aplicar TTL de caché de permisos; si persiste 403,
-- cerrar sesión / volver a entrar o esperar unos minutos según configuración.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = N'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

IF NOT EXISTS (
    SELECT 1
    FROM Permiso
    WHERE CodigoRecurso = N'VENTAS'
      AND CodigoAccion = N'INCENTIVOS_POR_PUNTOS_CONSULTAR'
      AND API = N'/api/ventas/v1/incentivos-por-puntos/consultar'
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
        N'INCENTIVOS_POR_PUNTOS_CONSULTAR',
        N'Consultar incentivos por puntos (tabla por agencia)',
        N'/api/ventas/v1/incentivos-por-puntos/consultar',
        N'POST consulta incentivos por puntos con desglose por agencia (misma tubería que consultar-total)',
        1,
        1,
        @FechaCreacion,
        @FechaModificacion,
        @UsuarioAuditoria,
        @UsuarioAuditoria
    );
    PRINT N'Permiso insertado: INCENTIVOS_POR_PUNTOS_CONSULTAR (/api/ventas/v1/incentivos-por-puntos/consultar)';
END
ELSE
BEGIN
    PRINT N'El permiso ya existe: INCENTIVOS_POR_PUNTOS_CONSULTAR';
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
WHERE API = N'/api/ventas/v1/incentivos-por-puntos/consultar';
