-- ============================================================================
-- Script: Inserción de Catálogo Maestro y Detalles para Certificados
-- Descripción: Catálogo de variables dinámicas para certificados de Affinity
-- Autor: Sistema
-- Fecha: 2025-12-19
-- Ambiente: Producción
-- ============================================================================

USE [DB-nexsa-dev]
GO

SET NOCOUNT ON;
GO

-- ============================================================================
-- DECLARACIÓN DE VARIABLES
-- ============================================================================

DECLARE @IdCatalogoMaestro UNIQUEIDENTIFIER = NEWID();
-- ⚠️ IMPORTANTE: Obtener el company_id real del catálogo de empresas en Redis:
--    GET http://localhost:7006/api/catalogos/v1/catalogo/empresas
--    Buscar el campo "company_id" de la empresa deseada y reemplazar aquí
DECLARE @IdEmpresa UNIQUEIDENTIFIER = NULL; -- NULL temporal - reemplazar con company_id real del catálogo empresas
DECLARE @FechaActual DATETIME = GETDATE();

PRINT '============================================================================';
PRINT 'INICIANDO INSERCIÓN DE CATÁLOGO DE CERTIFICADOS';
PRINT '============================================================================';
PRINT '';
PRINT 'IdCatalogoMaestro: ' + CAST(@IdCatalogoMaestro AS VARCHAR(50));
PRINT 'Fecha de Ejecución: ' + CONVERT(VARCHAR, @FechaActual, 120);
PRINT '';

-- ============================================================================
-- VALIDACIÓN: Verificar que no exista el catálogo
-- ============================================================================

IF EXISTS (SELECT 1 FROM CATALOGOS.MAESTROS WHERE Codigo = 'CERTIFICADOS' AND IdEmpresa = @IdEmpresa)
BEGIN
    PRINT '⚠️  ADVERTENCIA: El catálogo "CERTIFICADOS" ya existe para esta empresa.';
    PRINT '   Abortando inserción para evitar duplicados.';
    PRINT '';
    PRINT '   Para forzar la inserción, ejecute primero:';
    PRINT '   DELETE FROM CATALOGOS.DETALLES WHERE IdCatalogoMaestro IN (SELECT IdCatalogoMaestro FROM CATALOGOS.MAESTROS WHERE Codigo = ''CERTIFICADOS'');';
    PRINT '   DELETE FROM CATALOGOS.MAESTROS WHERE Codigo = ''CERTIFICADOS'';';
    PRINT '';
    RETURN;
END

-- ============================================================================
-- INSERCIÓN: Catálogo Maestro "CERTIFICADOS"
-- ============================================================================

BEGIN TRY
    BEGIN TRANSACTION;

    PRINT '🔹 Insertando Catálogo Maestro "CERTIFICADOS"...';
    
    INSERT INTO CATALOGOS.MAESTROS 
    (
        IdCatalogoMaestro,
        IdEmpresa,
        Codigo,
        Valor,
        OrdenNivel,
        Activo,
        FechaCreacion,
        FechaActualizacion,
        FechaEliminacion
    )
    VALUES 
    (
        @IdCatalogoMaestro,                                     -- IdCatalogoMaestro
        @IdEmpresa,                                              -- IdEmpresa
        'CERTIFICADOS',                                          -- Codigo
        'Variables Dinámicas de Certificados de Affinity',      -- Valor
        1,                                                       -- OrdenNivel
        1,                                                       -- Activo
        @FechaActual,                                            -- FechaCreacion
        @FechaActual,                                            -- FechaActualizacion
        '1900-01-01'                                             -- FechaEliminacion (null equivalent)
    );

    PRINT '   ✅ Catálogo Maestro insertado correctamente.';
    PRINT '';

    -- ============================================================================
    -- INSERCIÓN: Detalles del Catálogo (16 Variables)
    -- ============================================================================

    PRINT '🔹 Insertando Detalles del Catálogo (Variables)...';
    PRINT '';

    -- -------------------------------------------------------------------------
    -- VARIABLES DE CERTIFICADOS (Todas en el mismo nivel)
    -- -------------------------------------------------------------------------
    
    INSERT INTO CATALOGOS.DETALLES 
    (IdCatalogoDetalle, IdCatalogoMaestro, IdEmpresa, Nivel, CodigoDetalle, Valor, OrdenNivel, OrdenRelacion, Activo, FechaCreacion, FechaActualizacion, FechaEliminacion)
    VALUES
    -- Variable 1: Nombres completos del cliente
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmNombres', 
     'Obtener de BD: Tabla CLIENTES - Concatenar nombres + apellidos', 1, 1, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 2: Solo nombres (sin apellidos)
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmSoloNombres', 
     'Obtener de BD: Tabla CLIENTES - Campo nombres', 2, 2, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 3: Solo apellidos (sin nombres)
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmSoloApellidos', 
     'Obtener de BD: Tabla CLIENTES - Campo apellidos', 3, 3, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 4: Número de identificación
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmIdentificacion', 
     'Obtener de BD: Tabla CLIENTES - Campo identificacion', 4, 4, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 5: Tipo de identificación
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmTipoIdentificacion', 
     'Obtener de catálogo Affinity: tiposIdentificacion - Campo description', 5, 5, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 6: Tipo de identificación 2 (duplicado)
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmTipoIdentificacion2', 
     'Obtener de catálogo Affinity: tiposIdentificacion - Campo description (duplicado)', 6, 6, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 7: Fecha de nacimiento
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmFechaNacimiento', 
     'Obtener de BD: Tabla CLIENTES - Campo fecha_nacimiento - Formato: DD/MM/YYYY', 7, 7, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 8: Nombre del plan
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmPlan', 
     'Obtener de catálogo Affinity: planes - Campo name', 8, 8, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 9: Número de póliza
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmNPoliza', 
     'Obtener de BD: Tabla POLIZAS - Campo numero_poliza', 9, 9, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 10: Precio mensual
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmPrecio', 
     'Obtener de catálogo Affinity: planes - Campo price - Formato: XX.XX', 10, 10, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 11: Coberturas (HTML)
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmCoberturas', 
     'Obtener de catálogo Affinity: planes - Campo coverages - Convertir JSON a tabla HTML', 11, 11, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 12: Código de imagen del plan
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@imgxplan', 
     'Obtener de catálogo Affinity: planes - Campo image_code o code', 12, 12, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 13: Tipo de cuenta
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmTipoCuenta', 
     'Obtener de catálogo Affinity: tiposCuenta - Campo name (AHORROS, CORRIENTE)', 13, 13, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 14: Número de cuenta
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmNCuenta', 
     'Obtener de BD: Tabla CLIENTES o CUENTAS_BANCARIAS - Campo numero_cuenta', 14, 14, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 15: Directorio base
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@directorio', 
     'Obtener de configuración: appsettings.json - CDN.BaseUrl o constante del sistema', 15, 15, 1, @FechaActual, @FechaActual, '1900-01-01'),
    
    -- Variable 16: Firma del cliente (opcional)
    (NEWID(), @IdCatalogoMaestro, @IdEmpresa, 1, '@prmFirma', 
     'Obtener de BD: Tabla CLIENTES - Campo url_firma (OPCIONAL - puede ser NULL)', 16, 16, 1, @FechaActual, @FechaActual, '1900-01-01');

    PRINT '   ✅ Total: 16 variables insertadas.';
    PRINT '';

    -- ============================================================================
    -- COMMIT Y VERIFICACIÓN
    -- ============================================================================

    COMMIT TRANSACTION;

    PRINT '============================================================================';
    PRINT '✅ INSERCIÓN COMPLETADA EXITOSAMENTE';
    PRINT '============================================================================';
    PRINT '';
    PRINT '📊 RESUMEN:';
    PRINT '   - Catálogo Maestro: 1 registro insertado';
    PRINT '   - Catálogo Detalles: 16 registros insertados';
    PRINT '   - Total de registros: 17';
    PRINT '';
    PRINT '';
    PRINT '🔍 VERIFICACIÓN:';
    PRINT '   Ejecute la siguiente consulta para verificar:';
    PRINT '   SELECT * FROM CATALOGOS.MAESTROS WHERE Codigo = ''CERTIFICADOS'';';
    PRINT '   SELECT * FROM CATALOGOS.DETALLES WHERE IdCatalogoMaestro = ''' + CAST(@IdCatalogoMaestro AS VARCHAR(50)) + ''' ORDER BY OrdenNivel;';
    PRINT '';

END TRY
BEGIN CATCH
    -- ============================================================================
    -- MANEJO DE ERRORES
    -- ============================================================================
    
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    PRINT '';
    PRINT '============================================================================';
    PRINT '❌ ERROR EN LA INSERCIÓN';
    PRINT '============================================================================';
    PRINT '';
    PRINT 'Número de Error: ' + CAST(ERROR_NUMBER() AS VARCHAR(10));
    PRINT 'Mensaje: ' + ERROR_MESSAGE();
    PRINT 'Línea: ' + CAST(ERROR_LINE() AS VARCHAR(10));
    PRINT 'Procedimiento: ' + ISNULL(ERROR_PROCEDURE(), 'Script Principal');
    PRINT '';
    PRINT 'La transacción ha sido revertida. No se insertó ningún dato.';
    PRINT '';

END CATCH;

SET NOCOUNT OFF;
GO

-- ============================================================================
-- FIN DEL SCRIPT
-- ============================================================================

