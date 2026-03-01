-- ============================================================================
-- Script: Permiso GET /api/ventas/v1/ficha-cliente/pagos
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API
--
-- Ruta cubierta:
--   GET /api/ventas/v1/ficha-cliente/pagos?idContratoAffinity={idContratoAffinity}
--
-- Los query parameters se ignoran en la normalización; en BD se registra solo
-- la ruta base: /api/ventas/v1/ficha-cliente/pagos
--
-- SoloRequiereAutenticacion=1: cualquier usuario autenticado puede acceder.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'VENTAS' AND CodigoAccion = 'FICHA_CLIENTE_PAGOS_CONSULTAR' AND API = '/api/ventas/v1/ficha-cliente/pagos')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'VENTAS', 'Ventas', 'FICHA_CLIENTE_PAGOS_CONSULTAR', 'Consultar pagos e instalmentos',
        '/api/ventas/v1/ficha-cliente/pagos', 'GET pagos e instalmentos por IdContratoAffinity (ficha cliente)',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
END;

COMMIT TRAN;

-- Verificación
SELECT
    IdPermiso,
    CodigoRecurso,
    CodigoAccion,
    API,
    SoloRequiereAutenticacion,
    Activo
FROM Permiso
WHERE API = '/api/ventas/v1/ficha-cliente/pagos';
