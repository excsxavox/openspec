-- ============================================================================
-- Script: Permiso GET /api/ventas/v1/ficha-cliente/pagos/exportar-pdf
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API.
--
-- Ruta cubierta:
--   GET /api/ventas/v1/ficha-cliente/pagos/exportar-pdf?idContratoAffinity={id}
--
-- Si recibes 403 "No tiene permiso para acceder a la ruta
-- /api/ventas/v1/ficha-cliente/pagos/exportar-pdf", ejecuta este script en la BD del Menu.
--
-- SoloRequiereAutenticacion=1: cualquier usuario autenticado puede acceder.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'VENTAS' AND CodigoAccion = 'FICHA_CLIENTE_PAGOS_EXPORTAR_PDF' AND API = '/api/ventas/v1/ficha-cliente/pagos/exportar-pdf')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'VENTAS', 'Ventas', 'FICHA_CLIENTE_PAGOS_EXPORTAR_PDF', 'Exportar pagos ficha cliente a PDF',
        '/api/ventas/v1/ficha-cliente/pagos/exportar-pdf', 'GET exportar pagos e instalmentos por IdContratoAffinity a PDF (ficha cliente)',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
    PRINT 'Permiso insertado: FICHA_CLIENTE_PAGOS_EXPORTAR_PDF (/api/ventas/v1/ficha-cliente/pagos/exportar-pdf)';
END
ELSE
BEGIN
    PRINT 'El permiso ya existe: FICHA_CLIENTE_PAGOS_EXPORTAR_PDF';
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
WHERE API = '/api/ventas/v1/ficha-cliente/pagos/exportar-pdf';
