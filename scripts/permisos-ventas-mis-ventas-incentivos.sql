-- ============================================================================
-- Script: Permisos Mis Ventas Incentivos (Ventas API v1)
-- ============================================================================
-- Base de datos: la que consume el middleware de permisos (típicamente la BD
-- del Menu API / Usuarios según despliegue; igual que
-- permiso-ventas-incentivos-por-agencia-consultar.sql).
--
-- Rutas cubiertas:
--   GET  /api/ventas/v1/mis-ventas-incentivos/parametros/tramos-comision
--   GET  /api/ventas/v1/mis-ventas-incentivos/parametros/puntos-por-producto
--   POST /api/ventas/v1/mis-ventas-incentivos/grilla-mensual/consultar
--
-- Si aparece 403 en alguna de estas rutas, ejecute este script en la BD correcta.
--
-- SoloRequiereAutenticacion = 1: cualquier usuario autenticado puede acceder
-- sin asignación explícita a ComponenteUI / Perfil. Para restringir por perfil,
-- cambie a 0 y asigne el permiso según su modelo.
-- ============================================================================

DECLARE @UsuarioAuditoria NVARCHAR(100) = N'SYSTEM';
DECLARE @FechaCreacion DATETIME2 = GETUTCDATE();
DECLARE @FechaModificacion DATETIME2 = GETUTCDATE();

BEGIN TRAN;

-- ---------------------------------------------------------------------------
-- 1) Tramos de comisión (parametrización MIS_VENTAS_TRAMO_COMISION)
-- ---------------------------------------------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM Permiso
    WHERE CodigoRecurso = N'VENTAS'
      AND CodigoAccion = N'MIS_VENTAS_INCENTIVOS_TRAMOS_COMISION_CONSULTAR'
      AND API = N'/api/ventas/v1/mis-ventas-incentivos/parametros/tramos-comision'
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
        N'MIS_VENTAS_INCENTIVOS_TRAMOS_COMISION_CONSULTAR',
        N'Consultar parámetros tramos comisión Mis Ventas',
        N'/api/ventas/v1/mis-ventas-incentivos/parametros/tramos-comision',
        N'GET parámetros de tramos de comisión por meta mensual (Mis Ventas)',
        1,
        1,
        @FechaCreacion,
        @FechaModificacion,
        @UsuarioAuditoria,
        @UsuarioAuditoria
    );
    PRINT N'Permiso insertado: MIS_VENTAS_INCENTIVOS_TRAMOS_COMISION_CONSULTAR';
END
ELSE
    PRINT N'Ya existe: MIS_VENTAS_INCENTIVOS_TRAMOS_COMISION_CONSULTAR';

-- ---------------------------------------------------------------------------
-- 2) Puntos por producto / plan (parametrización MIS_VENTAS_PRODUCTO_PUNTOS)
-- ---------------------------------------------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM Permiso
    WHERE CodigoRecurso = N'VENTAS'
      AND CodigoAccion = N'MIS_VENTAS_INCENTIVOS_PUNTOS_POR_PRODUCTO_CONSULTAR'
      AND API = N'/api/ventas/v1/mis-ventas-incentivos/parametros/puntos-por-producto'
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
        N'MIS_VENTAS_INCENTIVOS_PUNTOS_POR_PRODUCTO_CONSULTAR',
        N'Consultar puntos por producto Mis Ventas',
        N'/api/ventas/v1/mis-ventas-incentivos/parametros/puntos-por-producto',
        N'GET parámetros de puntos por plan/producto (Mis Ventas)',
        1,
        1,
        @FechaCreacion,
        @FechaModificacion,
        @UsuarioAuditoria,
        @UsuarioAuditoria
    );
    PRINT N'Permiso insertado: MIS_VENTAS_INCENTIVOS_PUNTOS_POR_PRODUCTO_CONSULTAR';
END
ELSE
    PRINT N'Ya existe: MIS_VENTAS_INCENTIVOS_PUNTOS_POR_PRODUCTO_CONSULTAR';

-- ---------------------------------------------------------------------------
-- 3) Grilla mensual (metas + detalle por mes + cumplimiento)
-- ---------------------------------------------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM Permiso
    WHERE CodigoRecurso = N'VENTAS'
      AND CodigoAccion = N'MIS_VENTAS_INCENTIVOS_GRILLA_MENSUAL_CONSULTAR'
      AND API = N'/api/ventas/v1/mis-ventas-incentivos/grilla-mensual/consultar'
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
        N'MIS_VENTAS_INCENTIVOS_GRILLA_MENSUAL_CONSULTAR',
        N'Consultar grilla mensual Mis Ventas',
        N'/api/ventas/v1/mis-ventas-incentivos/grilla-mensual/consultar',
        N'POST grilla mensual Mis Ventas (contexto fechas/alcance, metas y filas por mes)',
        1,
        1,
        @FechaCreacion,
        @FechaModificacion,
        @UsuarioAuditoria,
        @UsuarioAuditoria
    );
    PRINT N'Permiso insertado: MIS_VENTAS_INCENTIVOS_GRILLA_MENSUAL_CONSULTAR';
END
ELSE
    PRINT N'Ya existe: MIS_VENTAS_INCENTIVOS_GRILLA_MENSUAL_CONSULTAR';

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
WHERE API LIKE N'/api/ventas/v1/mis-ventas-incentivos/%'
ORDER BY API;
