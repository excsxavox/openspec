-- ============================================================================
-- Script: Permiso POST /api/ventas/v1/incentivos-por-agencia/consultar
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API.
--
-- Ruta cubierta:
--   POST /api/ventas/v1/incentivos-por-agencia/consultar
--   (body JSON: ConsultarIncentivosPorAgenciaRequest / filtros de la pantalla)
--
-- Si recibes 403 "No tiene permiso para acceder a la ruta
-- /api/ventas/v1/incentivos-por-agencia/consultar", ejecuta este script en la BD del Menu.
--
-- SoloRequiereAutenticacion = 1: cualquier usuario autenticado puede acceder
-- (no requiere asignación explícita a ComponenteUI / Perfil).
-- Si en su entorno deben usar solo perfiles concretos, cambie a 0 y asigne el permiso
-- al componente o perfil correspondiente según su modelo.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = N'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

IF NOT EXISTS (
    SELECT 1
    FROM Permiso
    WHERE CodigoRecurso = N'VENTAS'
      AND CodigoAccion = N'INCENTIVOS_POR_AGENCIA_CONSULTAR'
      AND API = N'/api/ventas/v1/incentivos-por-agencia/consultar'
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
        N'INCENTIVOS_POR_AGENCIA_CONSULTAR',
        N'Consultar incentivos por agencia',
        N'/api/ventas/v1/incentivos-por-agencia/consultar',
        N'POST consulta tabla de incentivos por agencia (meses, ejecutivos, totales)',
        1,
        1,
        @FechaCreacion,
        @FechaModificacion,
        @UsuarioAuditoria,
        @UsuarioAuditoria
    );
    PRINT N'Permiso insertado: INCENTIVOS_POR_AGENCIA_CONSULTAR (/api/ventas/v1/incentivos-por-agencia/consultar)';
END
ELSE
BEGIN
    PRINT N'El permiso ya existe: INCENTIVOS_POR_AGENCIA_CONSULTAR';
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
WHERE API = N'/api/ventas/v1/incentivos-por-agencia/consultar';
