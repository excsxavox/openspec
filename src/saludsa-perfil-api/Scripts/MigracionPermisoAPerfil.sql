-- ============================================================================
-- SCRIPT DE MIGRACIÓN: PERMISO DE PERFIL A MENU
-- ============================================================================
-- Este script migra los datos de la tabla Permiso desde la base de datos
-- del microservicio de Perfil hacia la base de datos del microservicio de Menu.
--
-- IMPORTANTE: 
-- 1. Ejecutar este script en la base de datos de Menu
-- 2. Asegurarse de tener acceso a ambas bases de datos
-- 3. Ejecutar en horario de mantenimiento
-- 4. Hacer backup antes de ejecutar
-- ============================================================================

-- Paso 1: Verificar que la tabla Permiso existe en Menu y está vacía
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Permiso')
BEGIN
    PRINT 'ERROR: La tabla Permiso no existe en la base de datos de Menu. Ejecutar migraciones primero.';
    RETURN;
END

IF EXISTS (SELECT TOP 1 * FROM Permiso)
BEGIN
    PRINT 'ADVERTENCIA: La tabla Permiso en Menu ya contiene datos. Verificar antes de continuar.';
    -- Descomentar la siguiente línea para abortar si hay datos:
    -- RETURN;
END

-- Paso 2: Insertar datos desde la base de datos de Perfil
-- NOTA: Ajustar el nombre del servidor y la base de datos según tu configuración
DECLARE @ServidorPerfil NVARCHAR(255) = 'localhost'; -- Cambiar según tu configuración
DECLARE @BaseDatosPerfil NVARCHAR(255) = 'SaludSa_Perfil'; -- Cambiar según tu configuración
DECLARE @SQL NVARCHAR(MAX);

SET @SQL = N'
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
    NULL AS API, -- Campo nuevo, puede ser NULL inicialmente
    DescripcionPermiso,
    Activo,
    FechaCreacion,
    FechaModificacion,
    FechaEliminacion,
    UsuarioCreacion,
    UsuarioModificacion,
    UsuarioEliminacion
FROM [' + @ServidorPerfil + '].[' + @BaseDatosPerfil + '].dbo.Permisos
WHERE NOT EXISTS (
    SELECT 1 FROM Permiso p 
    WHERE p.IdPermiso = [' + @ServidorPerfil + '].[' + @BaseDatosPerfil + '].dbo.Permisos.IdPermiso
);

SELECT @@ROWCOUNT AS RegistrosInsertados;
';

-- Ejecutar el script dinámico
EXEC sp_executesql @SQL;

PRINT 'Migración de Permiso completada.';

-- Paso 3: Verificar integridad
SELECT 
    COUNT(*) AS TotalPermisos,
    COUNT(DISTINCT CodigoRecurso) AS RecursosUnicos,
    COUNT(DISTINCT CodigoAccion) AS AccionesUnicas
FROM Permiso;

-- Paso 4: Verificar que no haya duplicados por CodigoRecurso + CodigoAccion
SELECT 
    CodigoRecurso,
    CodigoAccion,
    COUNT(*) AS Cantidad
FROM Permiso
GROUP BY CodigoRecurso, CodigoAccion
HAVING COUNT(*) > 1;

IF @@ROWCOUNT > 0
BEGIN
    PRINT 'ADVERTENCIA: Se encontraron permisos duplicados por CodigoRecurso + CodigoAccion';
END
ELSE
BEGIN
    PRINT 'Verificación de duplicados: OK';
END

-- ============================================================================
-- NOTA POSTERIOR A LA MIGRACIÓN:
-- 1. Verificar que todos los permisos se migraron correctamente
-- 2. Validar que las relaciones en PerfilPermiso siguen funcionando
-- 3. La tabla Permisos en Perfil puede mantenerse temporalmente como backup
-- 4. Después de validar, se puede eliminar la tabla Permisos de Perfil
-- ============================================================================

