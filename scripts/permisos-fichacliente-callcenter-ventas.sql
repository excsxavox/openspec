-- ============================================================================
-- Script: Permiso Ficha Cliente Call Center (Ventas API)
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API
--
-- Ruta cubierta:
--   GET /api/ventas/v1/fichacliente-callcenter (query: idCliente)
--
-- SoloRequiereAutenticacion=1: cualquier usuario autenticado puede acceder
-- (no requiere asignación a ComponenteUI/Perfil).
--
-- Si recibes 403 "El usuario no tiene permiso para acceder a la ruta
-- /api/ventas/v1/fichacliente-callcenter", ejecuta este script en la BD del Menu.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

-- GET /api/ventas/v1/fichacliente-callcenter
IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'VENTAS' AND CodigoAccion = 'FICHA_CLIENTE_CALLCENTER' AND API = '/api/ventas/v1/fichacliente-callcenter')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'VENTAS', 'Ventas', 'FICHA_CLIENTE_CALLCENTER', 'Ficha Cliente Call Center',
        '/api/ventas/v1/fichacliente-callcenter', 'Obtiene la ficha cliente para call center (incidentes, cancelaciones, control calidad, citas, servicio cliente, welcome campaign, complaint)',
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
WHERE API = '/api/ventas/v1/fichacliente-callcenter';
