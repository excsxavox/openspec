-- ============================================================================
-- Script: Permisos de Digitalización (Ventas API)
-- ============================================================================
-- Base de datos: Menu API (la que usa SaludSa.Menu.Api)
-- Ejecutar en: SSMS o similar, conectado a la BD del Menu API
--
-- Rutas cubiertas:
--   POST /api/ventas/v1/digitalizacion/buscar (con body y FiltrosDinamicos de zonificación)
--   GET  /api/ventas/v1/digitalizacion/ventas/{id}/documentos
--   POST /api/ventas/v1/digitalizacion/ventas/{id}/documentos
--   DELETE /api/ventas/v1/digitalizacion/documentos/{id}
--
-- SoloRequiereAutenticacion=1: cualquier usuario autenticado puede acceder
-- (no requiere asignación a ComponenteUI/Perfil).
--
-- IMPORTANTE: Si recibes 403 en /ventas/undefined/documentos, el frontend
-- está llamando antes de tener el ID de la venta. Corrige el frontend para
-- cargar primero idVenta y luego hacer la petición.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

-- 1. GET /api/ventas/v1/digitalizacion/buscar
IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'VENTAS' AND CodigoAccion = 'DIGITALIZACION_BUSCAR' AND API = '/api/ventas/v1/digitalizacion/buscar')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'VENTAS', 'Ventas', 'DIGITALIZACION_BUSCAR', 'Consultar Digitalización',
        '/api/ventas/v1/digitalizacion/buscar', 'Consulta ventas para digitalización con filtros',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
END;

-- 2. GET /api/ventas/v1/digitalizacion/ventas/{id}/documentos
IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'VENTAS' AND CodigoAccion = 'DIGITALIZACION_DOCUMENTOS_CONSULTAR' AND API = '/api/ventas/v1/digitalizacion/ventas/{id}/documentos')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'VENTAS', 'Ventas', 'DIGITALIZACION_DOCUMENTOS_CONSULTAR', 'Consultar Documentos de Venta',
        '/api/ventas/v1/digitalizacion/ventas/{id}/documentos', 'Obtiene los documentos asociados a una venta',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
END;

-- 3. POST /api/ventas/v1/digitalizacion/ventas/{id}/documentos
IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'VENTAS' AND CodigoAccion = 'DIGITALIZACION_DOCUMENTOS_CREAR' AND API = '/api/ventas/v1/digitalizacion/ventas/{id}/documentos')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'VENTAS', 'Ventas', 'DIGITALIZACION_DOCUMENTOS_CREAR', 'Crear Documento en Venta',
        '/api/ventas/v1/digitalizacion/ventas/{id}/documentos', 'Crea un nuevo documento asociado a una venta',
        1, 1, @FechaCreacion, @FechaModificacion, @UsuarioAuditoria, @UsuarioAuditoria
    );
END;

-- 4. DELETE /api/ventas/v1/digitalizacion/documentos/{id}
IF NOT EXISTS (SELECT 1 FROM Permiso WHERE CodigoRecurso = 'VENTAS' AND CodigoAccion = 'DIGITALIZACION_DOCUMENTOS_ELIMINAR' AND API = '/api/ventas/v1/digitalizacion/documentos/{id}')
BEGIN
    INSERT INTO Permiso (
        IdPermiso, CodigoRecurso, NombreRecurso, CodigoAccion, NombreAccion, API, DescripcionPermiso,
        SoloRequiereAutenticacion, Activo, FechaCreacion, FechaModificacion, UsuarioCreacion, UsuarioModificacion
    )
    VALUES (
        NEWID(), 'VENTAS', 'Ventas', 'DIGITALIZACION_DOCUMENTOS_ELIMINAR', 'Eliminar Documento',
        '/api/ventas/v1/digitalizacion/documentos/{id}', 'Elimina un documento de digitalización',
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
WHERE API LIKE '/api/ventas/v1/digitalizacion%'
ORDER BY API;
