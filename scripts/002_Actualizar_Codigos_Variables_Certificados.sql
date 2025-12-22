-- ============================================================================
-- Script para actualizar los códigos de variables del catálogo CERTIFICADOS
-- Agrega corchetes [] a los códigos para que coincidan con el formato del HTML
-- ============================================================================

USE [nexsa-db];
GO

PRINT '============================================================================';
PRINT 'ACTUALIZANDO CÓDIGOS DE VARIABLES DEL CATÁLOGO CERTIFICADOS';
PRINT '============================================================================';
PRINT '';

-- ============================================================================
-- Validar que existe el catálogo CERTIFICADOS
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM CATALOGOS.MAESTROS WHERE Codigo = 'CERTIFICADOS')
BEGIN
    PRINT '❌ ERROR: No existe el catálogo CERTIFICADOS';
    PRINT '   Ejecute primero el script 001_Catalogo_Certificados.sql';
    RETURN;
END

DECLARE @IdCatalogoMaestro UNIQUEIDENTIFIER;
SELECT @IdCatalogoMaestro = IdCatalogoMaestro 
FROM CATALOGOS.MAESTROS 
WHERE Codigo = 'CERTIFICADOS';

PRINT '✅ Catálogo CERTIFICADOS encontrado: ' + CAST(@IdCatalogoMaestro AS VARCHAR(50));
PRINT '';

-- ============================================================================
-- Actualizar códigos de variables agregando corchetes []
-- ============================================================================
BEGIN TRY
    BEGIN TRANSACTION;

    PRINT 'Actualizando códigos de variables...';
    PRINT '';

    -- 1. @prmNombres → [@prmNombres]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmNombres]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmNombres';
    PRINT '  ✓ @prmNombres → [@prmNombres]';

    -- 2. @prmApellidos → [@prmApellidos]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmApellidos]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmApellidos';
    PRINT '  ✓ @prmApellidos → [@prmApellidos]';

    -- 3. @prmNombresCompletos → [@prmNombresCompletos]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmNombresCompletos]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmNombresCompletos';
    PRINT '  ✓ @prmNombresCompletos → [@prmNombresCompletos]';

    -- 4. @prmIdentificacion → [@prmIdentificacion]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmIdentificacion]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmIdentificacion';
    PRINT '  ✓ @prmIdentificacion → [@prmIdentificacion]';

    -- 5. @prmTipoIdentificacion → [@prmTipoIdentificacion]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmTipoIdentificacion]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmTipoIdentificacion';
    PRINT '  ✓ @prmTipoIdentificacion → [@prmTipoIdentificacion]';

    -- 6. @prmFechaNacimiento → [@prmFechaNacimiento]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmFechaNacimiento]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmFechaNacimiento';
    PRINT '  ✓ @prmFechaNacimiento → [@prmFechaNacimiento]';

    -- 7. @prmPlan → [@prmPlan]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmPlan]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmPlan';
    PRINT '  ✓ @prmPlan → [@prmPlan]';

    -- 8. @prmPoliza → [@prmPoliza]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmPoliza]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmPoliza';
    PRINT '  ✓ @prmPoliza → [@prmPoliza]';

    -- 9. @prmPrecio → [@prmPrecio]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmPrecio]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmPrecio';
    PRINT '  ✓ @prmPrecio → [@prmPrecio]';

    -- 10. @prmCoberturas → [@prmCoberturas]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmCoberturas]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmCoberturas';
    PRINT '  ✓ @prmCoberturas → [@prmCoberturas]';

    -- 11. @prmImagenPlan → [@prmImagenPlan]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmImagenPlan]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmImagenPlan';
    PRINT '  ✓ @prmImagenPlan → [@prmImagenPlan]';

    -- 12. @prmTipoCuenta → [@prmTipoCuenta]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmTipoCuenta]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmTipoCuenta';
    PRINT '  ✓ @prmTipoCuenta → [@prmTipoCuenta]';

    -- 13. @prmNumeroCuenta → [@prmNumeroCuenta]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmNumeroCuenta]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmNumeroCuenta';
    PRINT '  ✓ @prmNumeroCuenta → [@prmNumeroCuenta]';

    -- 14. @prmDirectorioBase → [@prmDirectorioBase]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmDirectorioBase]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmDirectorioBase';
    PRINT '  ✓ @prmDirectorioBase → [@prmDirectorioBase]';

    -- 15. @prmFirma → [@prmFirma]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmFirma]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmFirma';
    PRINT '  ✓ @prmFirma → [@prmFirma]';

    -- 16. @prmTipoIdentificacion2 → [@prmTipoIdentificacion2]
    UPDATE CATALOGOS.DETALLES
    SET CodigoDetalle = '[@prmTipoIdentificacion2]'
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
      AND CodigoDetalle = '@prmTipoIdentificacion2';
    PRINT '  ✓ @prmTipoIdentificacion2 → [@prmTipoIdentificacion2]';

    COMMIT TRANSACTION;

    PRINT '';
    PRINT '============================================================================';
    PRINT '✅ ACTUALIZACIÓN COMPLETADA EXITOSAMENTE';
    PRINT '============================================================================';
    PRINT '';
    PRINT 'Total de variables actualizadas: 16';
    PRINT '';
    PRINT 'Ahora los códigos en la BD coinciden con el formato del HTML de Affinity.';
    PRINT 'Ejemplo: [@prmNombres] reemplazará correctamente [Juan Pérez] en el HTML.';
    PRINT '';

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    PRINT '';
    PRINT '❌ ERROR AL ACTUALIZAR CÓDIGOS DE VARIABLES';
    PRINT 'Error: ' + ERROR_MESSAGE();
    PRINT 'Línea: ' + CAST(ERROR_LINE() AS VARCHAR(10));
    PRINT '';
END CATCH;

-- ============================================================================
-- Verificar resultados
-- ============================================================================
PRINT '============================================================================';
PRINT 'VERIFICACIÓN DE CÓDIGOS ACTUALIZADOS:';
PRINT '============================================================================';
PRINT '';

SELECT 
    CodigoDetalle AS [Código Variable],
    Valor AS [Descripción],
    OrdenNivel AS [Orden]
FROM CATALOGOS.DETALLES
WHERE IdCatalogoMaestro = @IdCatalogoMaestro
  AND Activo = 1
ORDER BY OrdenNivel;

PRINT '';
PRINT '============================================================================';
PRINT 'FIN DEL SCRIPT';
PRINT '============================================================================';
GO

