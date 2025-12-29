-- ============================================================================
-- SCRIPT PARA ELIMINAR TABLA PERMISO DE PERFIL (EJECUTAR DESPUÉS DE MIGRACIÓN)
-- ============================================================================
-- IMPORTANTE: 
-- 1. Solo ejecutar DESPUÉS de verificar que la migración fue exitosa
-- 2. Hacer backup completo de la base de datos antes de ejecutar
-- 3. Verificar que no hay referencias activas a la tabla Permisos
-- 4. La tabla PerfilPermisos mantendrá el IdPermiso como GUID sin FK
-- ============================================================================

USE [SaludSa_Perfil]; -- Cambiar según tu configuración
GO

-- Paso 1: Verificar que no hay referencias activas con FK
-- (Esto debería estar resuelto ya que eliminamos la FK en el código)

-- Paso 2: Verificar que la tabla existe
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Permisos')
BEGIN
    PRINT 'La tabla Permisos no existe. Nada que eliminar.';
    RETURN;
END

-- Paso 3: Verificar que la migración se completó exitosamente
-- (Este paso debe hacerse manualmente verificando en Menu)

PRINT 'ADVERTENCIA: Asegúrate de haber verificado que la migración a Menu fue exitosa.';
PRINT 'Presiona cualquier tecla para continuar o cancela este script.';
-- En producción, descomentar la siguiente línea después de verificar:
-- WAITFOR DELAY '00:00:05';

-- Paso 4: Eliminar índices relacionados primero
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Permisos_Recurso_Accion' AND object_id = OBJECT_ID('Permisos'))
BEGIN
    DROP INDEX IX_Permisos_Recurso_Accion ON Permisos;
    PRINT 'Índice IX_Permisos_Recurso_Accion eliminado';
END

IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Permisos_CodigoRecurso' AND object_id = OBJECT_ID('Permisos'))
BEGIN
    DROP INDEX IX_Permisos_CodigoRecurso ON Permisos;
    PRINT 'Índice IX_Permisos_CodigoRecurso eliminado';
END

IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Permisos_Activo' AND object_id = OBJECT_ID('Permisos'))
BEGIN
    DROP INDEX IX_Permisos_Activo ON Permisos;
    PRINT 'Índice IX_Permisos_Activo eliminado';
END

-- Paso 5: Eliminar la tabla
-- DESCOMENTAR SOLO DESPUÉS DE VERIFICAR LA MIGRACIÓN:
-- DROP TABLE Permisos;
-- PRINT 'Tabla Permisos eliminada exitosamente.';

PRINT 'Script completado. La tabla Permisos NO fue eliminada (línea comentada).';
PRINT 'Descomentar la línea DROP TABLE después de verificar la migración.';

GO

