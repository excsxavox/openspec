-- ============================================================================
-- Script: Permisos para pagos de ficha cliente (Ventas API)
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API.
--
-- Si recibes 403 "No tiene permiso para acceder a la ruta
-- /api/ventas/v1/ficha-cliente/pagos" (o a ficha-cliente/ficha/pagos/...),
-- ejecuta este script en la BD del Menu.
--
-- Rutas cubiertas:
--   1) GET /api/ventas/v1/ficha-cliente/pagos?idContratoAffinity={id}
--   2) GET /api/ventas/v1/ficha-cliente/ficha/pagos/{idVenta}
--
-- SoloRequiereAutenticacion=1: cualquier usuario autenticado puede acceder.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

-- 1) GET /api/ventas/v1/ficha-cliente/pagos (query: idContratoAffinity)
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

-- 2) GET /api/ventas/v1/ficha-cliente/ficha/pagos/{idVenta} (pagos + dependientes por idVenta)
IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'VENTAS' AND CodigoAccion = 'FICHA_CLIENTE_FICHA_PAGOS_CONSULTAR' AND API = '/api/ventas/v1/ficha-cliente/ficha/pagos/{id}')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'VENTAS', 'Ventas', 'FICHA_CLIENTE_FICHA_PAGOS_CONSULTAR', 'Consultar pagos y dependientes por idVenta',
        '/api/ventas/v1/ficha-cliente/ficha/pagos/{id}', 'GET pagos e instalmentos y dependientes por idVenta (ficha cliente)',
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
WHERE API LIKE '/api/ventas/v1/ficha-cliente/%pagos%'
ORDER BY API;
