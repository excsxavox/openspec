-- ============================================================================
-- Script: Permisos GET embed Power BI (Reportes API)
-- ============================================================================
-- Base de datos: Menu API (SaludSa.Menu.Api) — misma BD que el resto de Permiso.
-- Ejecutar en dev/test/prod según corresponda.
--
-- Rutas cubiertas (deben coincidir EXACTAMENTE con lo que valida el middleware
-- tras el gateway; normalmente: GET + path sin prefijo de producto APIM):
--   GET /api/reportes/v1/powerbi/embed/grc_indicadores
--   GET /api/reportes/v1/powerbi/embed/adm_indicadores
--   GET /api/reportes/v1/powerbi/embed/ven_indicadores
--
-- El front en /bi/gerencias llama a grc_indicadores. Si ves 403 con mensaje
-- "No tiene permiso para acceder a la ruta .../embed/grc_indicadores",
-- falta ejecutar este script en la BD del Menu (no basta con cambiar solo el API C#).
--
-- SoloRequiereAutenticacion = 1: cualquier usuario con sesión válida puede
-- obtener el token de embed (mismo criterio que digitalización exportar).
-- Si en tu entorno deben acceder solo perfiles con BI_GERENCIAS / etc.,
-- tras corregir la lógica de validación en Menu podrás usar 0 y ComponenteUiPermiso.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

-- GRC (Gerencias)
IF NOT EXISTS (
    SELECT 1 FROM dbo.Permiso
    WHERE CodigoRecurso = 'REPORTES'
      AND CodigoAccion = 'POWERBI_EMBED_GRC'
      AND API = '/api/reportes/v1/powerbi/embed/grc_indicadores')
BEGIN
    INSERT INTO dbo.Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'REPORTES', 'Reportes', 'POWERBI_EMBED_GRC', 'Power BI embed Gerencias',
        '/api/reportes/v1/powerbi/embed/grc_indicadores', 'Token embed Power BI indicadores gerencias',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
    PRINT '✓ Permiso creado: POWERBI_EMBED_GRC';
END
ELSE
    PRINT '⊗ Ya existe: POWERBI_EMBED_GRC';

-- ADM (Administradores)
IF NOT EXISTS (
    SELECT 1 FROM dbo.Permiso
    WHERE CodigoRecurso = 'REPORTES'
      AND CodigoAccion = 'POWERBI_EMBED_ADM'
      AND API = '/api/reportes/v1/powerbi/embed/adm_indicadores')
BEGIN
    INSERT INTO dbo.Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'REPORTES', 'Reportes', 'POWERBI_EMBED_ADM', 'Power BI embed Administradores',
        '/api/reportes/v1/powerbi/embed/adm_indicadores', 'Token embed Power BI indicadores administradores',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
    PRINT '✓ Permiso creado: POWERBI_EMBED_ADM';
END
ELSE
    PRINT '⊗ Ya existe: POWERBI_EMBED_ADM';

-- VEN (Vendedores)
IF NOT EXISTS (
    SELECT 1 FROM dbo.Permiso
    WHERE CodigoRecurso = 'REPORTES'
      AND CodigoAccion = 'POWERBI_EMBED_VEN'
      AND API = '/api/reportes/v1/powerbi/embed/ven_indicadores')
BEGIN
    INSERT INTO dbo.Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'REPORTES', 'Reportes', 'POWERBI_EMBED_VEN', 'Power BI embed Vendedores',
        '/api/reportes/v1/powerbi/embed/ven_indicadores', 'Token embed Power BI indicadores vendedores',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
    PRINT '✓ Permiso creado: POWERBI_EMBED_VEN';
END
ELSE
    PRINT '⊗ Ya existe: POWERBI_EMBED_VEN';

COMMIT TRAN;

SELECT IdPermiso, CodigoAccion, API, SoloRequiereAutenticacion, Activo
FROM dbo.Permiso
WHERE API LIKE '/api/reportes/v1/powerbi/embed/%'
ORDER BY API;
