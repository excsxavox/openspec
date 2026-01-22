-- ============================================
-- Script para eliminar tablas reemplazadas por la nueva arquitectura
-- IMPORTANTE: Hacer backup de la base de datos antes de ejecutar este script
-- ============================================

USE [DB-ventas-nexsa];
GO

PRINT '============================================';
PRINT 'ELIMINACIÓN DE TABLAS REEMPLAZADAS';
PRINT '============================================';
PRINT '';

-- ============================================
-- PASO 1: Eliminar Foreign Keys que referencian las tablas antiguas
-- ============================================
PRINT 'PASO 1: Eliminando Foreign Keys...';

DECLARE @sqlFK NVARCHAR(MAX) = '';

SELECT @sqlFK = @sqlFK + 
    'ALTER TABLE [' + OBJECT_SCHEMA_NAME(parent_object_id) + '].[' + OBJECT_NAME(parent_object_id) + '] ' +
    'DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.foreign_keys
WHERE referenced_object_id IN (
    SELECT object_id 
    FROM sys.tables 
    WHERE name IN (
        'CERTIFICACION', 'DIGITALIZACION', 'DATOS_INMUEBLE', 'TIPO_ESTRUCTURA', 'VALIDACIONES_INMUEBLE',
        'CLIENTE', 'CLIENTE_TIPO', 'METODO_PAGO', 'TARJETA_CREDITO', 'TRANSFERENCIA_BANCARIA',
        'PLAN_VENTA', 'PAGO_VENTAS', 'VENTA_CLIENTE', 'VENTA', 'DATOS_FACTURACION',
        'CONTACTO_CONTRATANTE', 'CONTRATANTE', 'BENEFICIARIO', 'DatosContacto'
    )
    AND schema_id = SCHEMA_ID('dbo')
);

SELECT @sqlFK = @sqlFK + 
    'ALTER TABLE [' + OBJECT_SCHEMA_NAME(parent_object_id) + '].[' + OBJECT_NAME(parent_object_id) + '] ' +
    'DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.foreign_keys
WHERE referenced_object_id IN (
    SELECT object_id FROM sys.tables 
    WHERE name IN ('DatosInmuebles', 'TipoEstructuras', 'ValidacionesInmuebles')
    AND schema_id = SCHEMA_ID('Inmuebles')
);

SELECT @sqlFK = @sqlFK + 
    'ALTER TABLE [' + OBJECT_SCHEMA_NAME(parent_object_id) + '].[' + OBJECT_NAME(parent_object_id) + '] ' +
    'DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.foreign_keys
WHERE referenced_object_id IN (
    SELECT object_id FROM sys.tables 
    WHERE name IN ('MetodoPagos', 'DatosFacturaciones', 'TarjetaCreditos', 'TransferenciaBancarias', 'PagoVentas')
    AND schema_id = SCHEMA_ID('Pagos')
);

-- Eliminar Foreign Keys que referencian Ventas.MetodosPago
SELECT @sqlFK = @sqlFK + 
    'ALTER TABLE [' + OBJECT_SCHEMA_NAME(parent_object_id) + '].[' + OBJECT_NAME(parent_object_id) + '] ' +
    'DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.foreign_keys
WHERE referenced_object_id IN (
    SELECT object_id FROM sys.tables 
    WHERE name = 'MetodosPago'
    AND schema_id = SCHEMA_ID('Ventas')
);

-- Eliminar Foreign Keys que referencian ZonificacionVenta (en cualquier esquema)
SELECT @sqlFK = @sqlFK + 
    'ALTER TABLE [' + OBJECT_SCHEMA_NAME(parent_object_id) + '].[' + OBJECT_NAME(parent_object_id) + '] ' +
    'DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.foreign_keys
WHERE referenced_object_id IN (
    SELECT object_id FROM sys.tables 
    WHERE name = 'ZonificacionVenta'
);

IF @sqlFK <> ''
BEGIN
    EXEC sp_executesql @sqlFK;
    PRINT '   ✓ Foreign Keys eliminadas.';
END
ELSE
BEGIN
    PRINT '   ⚠ No se encontraron Foreign Keys para eliminar.';
END
GO

-- ============================================
-- PASO 2: Eliminar tablas del esquema dbo
-- ============================================
PRINT '';
PRINT 'PASO 2: Eliminando tablas del esquema dbo...';

IF EXISTS (SELECT * FROM sys.tables WHERE name = 'CERTIFICACION' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[CERTIFICACION]; PRINT '   ✓ dbo.CERTIFICACION eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'DIGITALIZACION' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[DIGITALIZACION]; PRINT '   ✓ dbo.DIGITALIZACION eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'DATOS_INMUEBLE' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[DATOS_INMUEBLE]; PRINT '   ✓ dbo.DATOS_INMUEBLE eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'TIPO_ESTRUCTURA' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[TIPO_ESTRUCTURA]; PRINT '   ✓ dbo.TIPO_ESTRUCTURA eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'VALIDACIONES_INMUEBLE' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[VALIDACIONES_INMUEBLE]; PRINT '   ✓ dbo.VALIDACIONES_INMUEBLE eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'CLIENTE' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[CLIENTE]; PRINT '   ✓ dbo.CLIENTE eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'CLIENTE_TIPO' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[CLIENTE_TIPO]; PRINT '   ✓ dbo.CLIENTE_TIPO eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'METODO_PAGO' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[METODO_PAGO]; PRINT '   ✓ dbo.METODO_PAGO eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'TARJETA_CREDITO' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[TARJETA_CREDITO]; PRINT '   ✓ dbo.TARJETA_CREDITO eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'TRANSFERENCIA_BANCARIA' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[TRANSFERENCIA_BANCARIA]; PRINT '   ✓ dbo.TRANSFERENCIA_BANCARIA eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'PLAN_VENTA' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[PLAN_VENTA]; PRINT '   ✓ dbo.PLAN_VENTA eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'PAGO_VENTAS' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[PAGO_VENTAS]; PRINT '   ✓ dbo.PAGO_VENTAS eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'VENTA_CLIENTE' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[VENTA_CLIENTE]; PRINT '   ✓ dbo.VENTA_CLIENTE eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'VENTA' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[VENTA]; PRINT '   ✓ dbo.VENTA eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'DATOS_FACTURACION' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[DATOS_FACTURACION]; PRINT '   ✓ dbo.DATOS_FACTURACION eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'CONTACTO_CONTRATANTE' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[CONTACTO_CONTRATANTE]; PRINT '   ✓ dbo.CONTACTO_CONTRATANTE eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'CONTRATANTE' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[CONTRATANTE]; PRINT '   ✓ dbo.CONTRATANTE eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'BENEFICIARIO' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[BENEFICIARIO]; PRINT '   ✓ dbo.BENEFICIARIO eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'DatosContacto' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[DatosContacto]; PRINT '   ✓ dbo.DatosContacto eliminada'; END
GO

-- ============================================
-- PASO 3: Eliminar tablas del esquema Inmuebles
-- ============================================
PRINT '';
PRINT 'PASO 3: Eliminando tablas del esquema Inmuebles...';
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'DatosInmuebles' AND schema_id = SCHEMA_ID('Inmuebles'))
BEGIN DROP TABLE [Inmuebles].[DatosInmuebles]; PRINT '   ✓ Inmuebles.DatosInmuebles eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'TipoEstructuras' AND schema_id = SCHEMA_ID('Inmuebles'))
BEGIN DROP TABLE [Inmuebles].[TipoEstructuras]; PRINT '   ✓ Inmuebles.TipoEstructuras eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'ValidacionesInmuebles' AND schema_id = SCHEMA_ID('Inmuebles'))
BEGIN DROP TABLE [Inmuebles].[ValidacionesInmuebles]; PRINT '   ✓ Inmuebles.ValidacionesInmuebles eliminada'; END
GO

-- ============================================
-- PASO 4: Eliminar tablas del esquema Pagos
-- ============================================
PRINT '';
PRINT 'PASO 4: Eliminando tablas del esquema Pagos...';
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'MetodoPagos' AND schema_id = SCHEMA_ID('Pagos'))
BEGIN DROP TABLE [Pagos].[MetodoPagos]; PRINT '   ✓ Pagos.MetodoPagos eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'DatosFacturaciones' AND schema_id = SCHEMA_ID('Pagos'))
BEGIN DROP TABLE [Pagos].[DatosFacturaciones]; PRINT '   ✓ Pagos.DatosFacturaciones eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'TarjetaCreditos' AND schema_id = SCHEMA_ID('Pagos'))
BEGIN DROP TABLE [Pagos].[TarjetaCreditos]; PRINT '   ✓ Pagos.TarjetaCreditos eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'TransferenciaBancarias' AND schema_id = SCHEMA_ID('Pagos'))
BEGIN DROP TABLE [Pagos].[TransferenciaBancarias]; PRINT '   ✓ Pagos.TransferenciaBancarias eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'PagoVentas' AND schema_id = SCHEMA_ID('Pagos'))
BEGIN DROP TABLE [Pagos].[PagoVentas]; PRINT '   ✓ Pagos.PagoVentas eliminada'; END
GO

-- ============================================
-- PASO 4.5: Eliminar Ventas.MetodosPago (ahora se maneja en Clientes.MetodosPago)
-- ============================================
PRINT '';
PRINT 'PASO 4.5: Eliminando Ventas.MetodosPago (reemplazada por Clientes.MetodosPago)...';
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'MetodosPago' AND schema_id = SCHEMA_ID('Ventas'))
BEGIN DROP TABLE [Ventas].[MetodosPago]; PRINT '   ✓ Ventas.MetodosPago eliminada (ahora se maneja en Clientes.MetodosPago)'; END
GO

-- ============================================
-- PASO 4.6: Eliminar ZonificacionVenta (no se usa, ya se maneja IdLugar directamente en Ventas)
-- ============================================
PRINT '';
PRINT 'PASO 4.6: Eliminando ZonificacionVenta (no se usa, ya se maneja IdLugar directamente en Ventas)...';
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'ZonificacionVenta' AND schema_id = SCHEMA_ID('dbo'))
BEGIN DROP TABLE [dbo].[ZonificacionVenta]; PRINT '   ✓ dbo.ZonificacionVenta eliminada'; END
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'ZonificacionVenta' AND schema_id = SCHEMA_ID('Ventas'))
BEGIN DROP TABLE [Ventas].[ZonificacionVenta]; PRINT '   ✓ Ventas.ZonificacionVenta eliminada'; END
GO

-- ============================================
-- PASO 5: Verificar y eliminar esquemas vacíos
-- ============================================
PRINT '';
PRINT 'PASO 5: Verificando esquemas vacíos...';
IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'Inmuebles')
BEGIN
    DECLARE @tablasInmuebles INT;
    SELECT @tablasInmuebles = COUNT(*) FROM sys.tables WHERE schema_id = SCHEMA_ID('Inmuebles');
    IF @tablasInmuebles = 0 BEGIN DROP SCHEMA [Inmuebles]; PRINT '   ✓ Esquema Inmuebles eliminado'; END
    ELSE PRINT '   ⚠ Esquema Inmuebles aún contiene ' + CAST(@tablasInmuebles AS VARCHAR) + ' tabla(s)';
END
IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'Pagos')
BEGIN
    DECLARE @tablasPagos INT;
    SELECT @tablasPagos = COUNT(*) FROM sys.tables WHERE schema_id = SCHEMA_ID('Pagos');
    IF @tablasPagos = 0 BEGIN DROP SCHEMA [Pagos]; PRINT '   ✓ Esquema Pagos eliminado'; END
    ELSE PRINT '   ⚠ Esquema Pagos aún contiene ' + CAST(@tablasPagos AS VARCHAR) + ' tabla(s)';
END
GO

PRINT '';
PRINT '============================================';
PRINT 'ELIMINACIÓN COMPLETADA';
PRINT '============================================';
GO
