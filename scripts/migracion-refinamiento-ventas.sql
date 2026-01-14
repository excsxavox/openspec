-- ============================================
-- Script de Migración: Refinamiento de Estructura de Ventas
-- Fecha: 2025-01-XX
-- Descripción: 
--   1. Renombrar tabla Personas a Intervinientes
--   2. Agregar campos RazonSocial, NombreComercial, GiroNegocio a Intervinientes
--   3. Modificar tabla Contactos: agregar IdCatTipoContacto, eliminar Telefono2/3, renombrar Telefono1 a Telefonos
--   4. Eliminar índice único de NumeroCertificado en Documentos
--   5. Actualizar referencias en tablas relacionadas
-- ============================================

BEGIN TRANSACTION;

DECLARE @FechaActual DATETIME = GETUTCDATE();
DECLARE @UsuarioMigracion NVARCHAR(100) = 'migración';

PRINT 'Iniciando migración de refinamiento de estructura de Ventas...';

-- ============================================
-- 1. RENOMBRAR TABLA Personas a Intervinientes
-- ============================================
PRINT '1. Renombrando tabla Clientes.Personas a Clientes.Intervinientes...';

-- Renombrar la tabla
EXEC sp_rename 'Clientes.Personas', 'Intervinientes';

PRINT '   ✓ Tabla renombrada exitosamente';

-- ============================================
-- 2. RENOMBRAR COLUMNA IdPersonas a IdIntervinientes
-- ============================================
PRINT '2. Renombrando columna IdPersonas a IdIntervinientes...';

-- Renombrar la columna PK
EXEC sp_rename 'Clientes.Intervinientes.IdPersonas', 'IdIntervinientes', 'COLUMN';

PRINT '   ✓ Columna PK renombrada exitosamente';

-- ============================================
-- 3. RENOMBRAR ÍNDICE ÚNICO
-- ============================================
PRINT '3. Renombrando índice único...';

-- Eliminar índice antiguo
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Personas_IdCompania_NumeroIdentificacion' AND object_id = OBJECT_ID('Clientes.Intervinientes'))
BEGIN
    DROP INDEX IX_Personas_IdCompania_NumeroIdentificacion ON Clientes.Intervinientes;
    PRINT '   ✓ Índice antiguo eliminado';
END

-- Crear nuevo índice con nombre actualizado
CREATE UNIQUE NONCLUSTERED INDEX IX_Intervinientes_IdCompania_NumeroIdentificacion
ON Clientes.Intervinientes (IdCompania, NumeroIdentificacion)
WHERE Activo = 1;

PRINT '   ✓ Nuevo índice creado exitosamente';

-- ============================================
-- 4. AGREGAR CAMPOS NUEVOS A Intervinientes
-- ============================================
PRINT '4. Agregando campos RazonSocial, NombreComercial, GiroNegocio...';

-- Agregar RazonSocial
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Intervinientes') AND name = 'RazonSocial')
BEGIN
    ALTER TABLE Clientes.Intervinientes
    ADD RazonSocial NVARCHAR(500) NULL;
    PRINT '   ✓ Campo RazonSocial agregado';
END
ELSE
    PRINT '   ⚠ Campo RazonSocial ya existe';

-- Agregar NombreComercial
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Intervinientes') AND name = 'NombreComercial')
BEGIN
    ALTER TABLE Clientes.Intervinientes
    ADD NombreComercial NVARCHAR(500) NULL;
    PRINT '   ✓ Campo NombreComercial agregado';
END
ELSE
    PRINT '   ⚠ Campo NombreComercial ya existe';

-- Agregar GiroNegocio
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Intervinientes') AND name = 'GiroNegocio')
BEGIN
    ALTER TABLE Clientes.Intervinientes
    ADD GiroNegocio NVARCHAR(500) NULL;
    PRINT '   ✓ Campo GiroNegocio agregado';
END
ELSE
    PRINT '   ⚠ Campo GiroNegocio ya existe';

-- ============================================
-- 5. ACTUALIZAR TABLA Clientes: RENOMBRAR FK
-- ============================================
PRINT '5. Actualizando tabla Clientes.Clientes...';

-- Renombrar columna IdPersonas a IdIntervinientes
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Clientes') AND name = 'IdPersonas')
BEGIN
    EXEC sp_rename 'Clientes.Clientes.IdPersonas', 'IdIntervinientes', 'COLUMN';
    PRINT '   ✓ Columna FK renombrada en Clientes.Clientes';
END
ELSE
    PRINT '   ⚠ Columna IdPersonas no existe en Clientes.Clientes (puede que ya esté renombrada)';

-- ============================================
-- 6. ACTUALIZAR TABLA Ventas: RENOMBRAR FK
-- ============================================
PRINT '6. Actualizando tabla Ventas.Ventas...';

-- Renombrar columna IdPersonaTipoFacturacion a IdIntervinienteTipoFacturacion
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'IdPersonaTipoFacturacion')
BEGIN
    EXEC sp_rename 'Ventas.Ventas.IdPersonaTipoFacturacion', 'IdIntervinienteTipoFacturacion', 'COLUMN';
    PRINT '   ✓ Columna FK renombrada en Ventas.Ventas';
END
ELSE
    PRINT '   ⚠ Columna IdPersonaTipoFacturacion no existe en Ventas.Ventas (puede que ya esté renombrada)';

-- ============================================
-- 7. MODIFICAR TABLA Contactos
-- ============================================
PRINT '7. Modificando tabla Clientes.Contactos...';

-- Agregar IdCatTipoContacto
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'IdCatTipoContacto')
BEGIN
    ALTER TABLE Clientes.Contactos
    ADD IdCatTipoContacto NVARCHAR(100) NOT NULL DEFAULT 'CONTACTO';
    PRINT '   ✓ Campo IdCatTipoContacto agregado';
END
ELSE
    PRINT '   ⚠ Campo IdCatTipoContacto ya existe';

-- Renombrar Telefono1 a Telefonos
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'Telefono1')
BEGIN
    EXEC sp_rename 'Clientes.Contactos.Telefono1', 'Telefonos', 'COLUMN';
    PRINT '   ✓ Columna Telefono1 renombrada a Telefonos';
    
    -- Actualizar tamaño del campo a 200
    ALTER TABLE Clientes.Contactos
    ALTER COLUMN Telefonos NVARCHAR(200) NOT NULL;
    PRINT '   ✓ Tamaño de Telefonos actualizado a 200';
END
ELSE
    PRINT '   ⚠ Columna Telefono1 no existe (puede que ya esté renombrada)';

-- Eliminar Telefono2
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'Telefono2')
BEGIN
    ALTER TABLE Clientes.Contactos
    DROP COLUMN Telefono2;
    PRINT '   ✓ Columna Telefono2 eliminada';
END
ELSE
    PRINT '   ⚠ Columna Telefono2 no existe';

-- Eliminar Telefono3
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'Telefono3')
BEGIN
    ALTER TABLE Clientes.Contactos
    DROP COLUMN Telefono3;
    PRINT '   ✓ Columna Telefono3 eliminada';
END
ELSE
    PRINT '   ⚠ Columna Telefono3 no existe';

-- ============================================
-- 8. ELIMINAR ÍNDICE ÚNICO DE NumeroCertificado
-- ============================================
PRINT '8. Eliminando índice único de NumeroCertificado en Ventas.Documentos...';

-- Eliminar índice único si existe
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Documentos_NumeroCertificado' AND object_id = OBJECT_ID('Ventas.Documentos'))
BEGIN
    DROP INDEX IX_Documentos_NumeroCertificado ON Ventas.Documentos;
    PRINT '   ✓ Índice único eliminado exitosamente';
END
ELSE
    PRINT '   ⚠ Índice único no existe (puede que ya haya sido eliminado)';

-- ============================================
-- 9. ACTUALIZAR CONSTRAINT DE FK EN Clientes
-- ============================================
PRINT '9. Actualizando constraint de FK en Clientes.Clientes...';

-- Eliminar constraint antiguo si existe
DECLARE @ConstraintName NVARCHAR(200);
SELECT @ConstraintName = name 
FROM sys.foreign_keys 
WHERE parent_object_id = OBJECT_ID('Clientes.Clientes') 
  AND referenced_object_id = OBJECT_ID('Clientes.Intervinientes');

IF @ConstraintName IS NOT NULL
BEGIN
    DECLARE @SqlDrop NVARCHAR(500) = 'ALTER TABLE Clientes.Clientes DROP CONSTRAINT ' + @ConstraintName;
    EXEC sp_executesql @SqlDrop;
    PRINT '   ✓ Constraint FK antiguo eliminado';
END

-- Crear nuevo constraint con nombre actualizado
IF NOT EXISTS (SELECT * FROM sys.foreign_keys 
               WHERE parent_object_id = OBJECT_ID('Clientes.Clientes') 
                 AND referenced_object_id = OBJECT_ID('Clientes.Intervinientes'))
BEGIN
    ALTER TABLE Clientes.Clientes
    ADD CONSTRAINT FK_Clientes_Intervinientes
    FOREIGN KEY (IdIntervinientes) REFERENCES Clientes.Intervinientes(IdIntervinientes)
    ON DELETE NO ACTION;
    PRINT '   ✓ Nuevo constraint FK creado';
END
ELSE
    PRINT '   ⚠ Constraint FK ya existe';

-- ============================================
-- VERIFICACIÓN FINAL
-- ============================================
PRINT '';
PRINT '============================================';
PRINT 'VERIFICACIÓN FINAL';
PRINT '============================================';

-- Verificar que la tabla Intervinientes existe
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Intervinientes' AND schema_id = SCHEMA_ID('Clientes'))
    PRINT '✓ Tabla Clientes.Intervinientes existe';
ELSE
    PRINT '✗ ERROR: Tabla Clientes.Intervinientes NO existe';

-- Verificar campos nuevos
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Intervinientes') AND name = 'RazonSocial')
    PRINT '✓ Campo RazonSocial existe';
ELSE
    PRINT '✗ ERROR: Campo RazonSocial NO existe';

IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Intervinientes') AND name = 'NombreComercial')
    PRINT '✓ Campo NombreComercial existe';
ELSE
    PRINT '✗ ERROR: Campo NombreComercial NO existe';

IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Intervinientes') AND name = 'GiroNegocio')
    PRINT '✓ Campo GiroNegocio existe';
ELSE
    PRINT '✗ ERROR: Campo GiroNegocio NO existe';

-- Verificar Contactos
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'IdCatTipoContacto')
    PRINT '✓ Campo IdCatTipoContacto existe en Contactos';
ELSE
    PRINT '✗ ERROR: Campo IdCatTipoContacto NO existe en Contactos';

IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'Telefonos')
    PRINT '✓ Campo Telefonos existe en Contactos';
ELSE
    PRINT '✗ ERROR: Campo Telefonos NO existe en Contactos';

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'Telefono2')
    PRINT '✓ Campo Telefono2 eliminado correctamente';
ELSE
    PRINT '✗ ERROR: Campo Telefono2 aún existe';

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'Telefono3')
    PRINT '✓ Campo Telefono3 eliminado correctamente';
ELSE
    PRINT '✗ ERROR: Campo Telefono3 aún existe';

-- Verificar que el índice único de NumeroCertificado fue eliminado
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Documentos_NumeroCertificado' AND object_id = OBJECT_ID('Ventas.Documentos'))
    PRINT '✓ Índice único de NumeroCertificado eliminado correctamente';
ELSE
    PRINT '✗ ERROR: Índice único de NumeroCertificado aún existe';

PRINT '';
PRINT '============================================';
PRINT 'Migración completada. Revisar resultados arriba.';
PRINT 'Si todo está correcto, ejecutar COMMIT TRANSACTION;';
PRINT 'Si hay errores, ejecutar ROLLBACK TRANSACTION;';
PRINT '============================================';

-- COMMIT de la transacción
COMMIT TRANSACTION;

PRINT '';
PRINT '============================================';
PRINT '✓ Migración completada y confirmada';
PRINT '============================================';
