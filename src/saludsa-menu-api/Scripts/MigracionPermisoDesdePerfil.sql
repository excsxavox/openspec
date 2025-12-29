-- ============================================================================
-- SCRIPT DE MIGRACIÓN: PERMISO DESDE PERFIL A MENU (ALTERNATIVO)
-- ============================================================================
-- Este script puede ejecutarse directamente si tienes acceso a ambas bases
-- de datos desde el mismo servidor SQL Server usando linked server o
-- ejecutando desde la base de datos de Menu con referencia a Perfil.
-- ============================================================================

-- Opción 1: Si ambas bases están en el mismo servidor
-- Ajustar los nombres de las bases de datos según tu configuración

USE [SaludSa_Menu]; -- Cambiar según tu configuración
GO

-- Verificar que la tabla existe y está vacía
IF EXISTS (SELECT TOP 1 * FROM Permiso)
BEGIN
    PRINT 'ADVERTENCIA: La tabla Permiso ya contiene datos.';
    -- Para forzar la migración completa, descomentar:
    -- TRUNCATE TABLE Permiso;
END

-- Insertar datos desde la base de datos de Perfil
INSERT INTO Permiso (
    IdPermiso,
    CodigoRecurso,
    NombreRecurso,
    CodigoAccion,
    NombreAccion,
    API,
    DescripcionPermiso,
    Activo,
    FechaCreacion,
    FechaModificacion,
    FechaEliminacion,
    UsuarioCreacion,
    UsuarioModificacion,
    UsuarioEliminacion
)
SELECT 
    IdPermiso,
    CodigoRecurso,
    NombreRecurso,
    CodigoAccion,
    NombreAccion,
    NULL AS API, -- Campo nuevo en Menu, puede ser NULL inicialmente
    DescripcionPermiso,
    Activo,
    FechaCreacion,
    FechaModificacion,
    FechaEliminacion,
    UsuarioCreacion,
    UsuarioModificacion,
    UsuarioEliminacion
FROM [SaludSa_Perfil].dbo.Permisos -- Cambiar según tu configuración
WHERE NOT EXISTS (
    SELECT 1 FROM Permiso p 
    WHERE p.IdPermiso = [SaludSa_Perfil].dbo.Permisos.IdPermiso
);

PRINT 'Migración completada. Registros insertados: ' + CAST(@@ROWCOUNT AS NVARCHAR(10));

-- Verificar integridad
SELECT 
    'Total de permisos migrados' AS Metrica,
    COUNT(*) AS Valor
FROM Permiso
UNION ALL
SELECT 
    'Recursos únicos',
    COUNT(DISTINCT CodigoRecurso)
FROM Permiso
UNION ALL
SELECT 
    'Acciones únicas',
    COUNT(DISTINCT CodigoAccion)
FROM Permiso;

-- Verificar duplicados
IF EXISTS (
    SELECT CodigoRecurso, CodigoAccion
    FROM Permiso
    GROUP BY CodigoRecurso, CodigoAccion
    HAVING COUNT(*) > 1
)
BEGIN
    PRINT 'ADVERTENCIA: Se encontraron permisos duplicados:';
    SELECT 
        CodigoRecurso,
        CodigoAccion,
        COUNT(*) AS Cantidad,
        STRING_AGG(CAST(IdPermiso AS NVARCHAR(36)), ', ') AS IdsPermisos
    FROM Permiso
    GROUP BY CodigoRecurso, CodigoAccion
    HAVING COUNT(*) > 1;
END
ELSE
BEGIN
    PRINT 'Verificación de duplicados: OK - No se encontraron duplicados';
END

GO

