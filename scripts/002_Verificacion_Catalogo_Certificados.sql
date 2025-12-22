-- ============================================================================
-- Script: Verificación de Catálogo Maestro y Detalles para Certificados
-- Descripción: Verifica que el catálogo de certificados se haya insertado correctamente
-- Autor: Sistema
-- Fecha: 2025-12-19
-- ============================================================================

USE [DB-nexsa-dev]
GO

SET NOCOUNT ON;
GO

PRINT '============================================================================';
PRINT 'VERIFICACIÓN DE CATÁLOGO DE CERTIFICADOS';
PRINT '============================================================================';
PRINT '';
PRINT 'Fecha de Verificación: ' + CONVERT(VARCHAR, GETDATE(), 120);
PRINT '';

-- ============================================================================
-- 1. VERIFICAR EXISTENCIA DEL CATÁLOGO MAESTRO
-- ============================================================================

PRINT '🔍 1. VERIFICANDO CATÁLOGO MAESTRO...';
PRINT '';

IF EXISTS (SELECT 1 FROM CATALOGOS.MAESTROS WHERE Codigo = 'CERTIFICADOS')
BEGIN
    SELECT 
        '✅ EXISTE' AS Estado,
        IdCatalogoMaestro,
        IdEmpresa,
        Codigo,
        Valor,
        OrdenNivel,
        CASE WHEN Activo = 1 THEN 'Sí' ELSE 'No' END AS Activo,
        FechaCreacion,
        FechaActualizacion
    FROM CATALOGOS.MAESTROS 
    WHERE Codigo = 'CERTIFICADOS';
    
    PRINT '';
END
ELSE
BEGIN
    PRINT '   ❌ ERROR: El catálogo maestro "CERTIFICADOS" NO EXISTE.';
    PRINT '';
    PRINT '   Acción requerida: Ejecute el script 001_Catalogo_Certificados.sql';
    PRINT '';
    RETURN;
END

-- ============================================================================
-- 2. VERIFICAR CANTIDAD DE DETALLES
-- ============================================================================

PRINT '🔍 2. VERIFICANDO CANTIDAD DE DETALLES...';
PRINT '';

DECLARE @CantidadDetalles INT;
DECLARE @IdCatalogoMaestro UNIQUEIDENTIFIER;

SELECT @IdCatalogoMaestro = IdCatalogoMaestro 
FROM CATALOGOS.MAESTROS 
WHERE Codigo = 'CERTIFICADOS';

SELECT @CantidadDetalles = COUNT(*) 
FROM CATALOGOS.DETALLES 
WHERE IdCatalogoMaestro = @IdCatalogoMaestro;

IF @CantidadDetalles = 16
BEGIN
    PRINT '   ✅ CORRECTO: Se encontraron ' + CAST(@CantidadDetalles AS VARCHAR(10)) + ' detalles (esperado: 16).';
    PRINT '';
END
ELSE
BEGIN
    PRINT '   ⚠️  ADVERTENCIA: Se encontraron ' + CAST(@CantidadDetalles AS VARCHAR(10)) + ' detalles (esperado: 16).';
    PRINT '';
    
    IF @CantidadDetalles < 16
    BEGIN
        PRINT '   Faltan ' + CAST(16 - @CantidadDetalles AS VARCHAR(10)) + ' variables.';
        PRINT '   Acción requerida: Re-ejecutar el script de inserción.';
    END
    ELSE
    BEGIN
        PRINT '   Existen ' + CAST(@CantidadDetalles - 16 AS VARCHAR(10)) + ' variables adicionales (posibles duplicados).';
        PRINT '   Acción requerida: Revisar los detalles manualmente.';
    END
    
    PRINT '';
END

-- ============================================================================
-- 3. LISTAR TODAS LAS VARIABLES POR CATEGORÍA
-- ============================================================================

PRINT '🔍 3. LISTADO DE VARIABLES POR CATEGORÍA...';
PRINT '';

SELECT 
    cd.OrdenNivel AS Orden,
    cd.CodigoDetalle AS Variable,
    LEFT(cd.Valor, 60) + '...' AS OrigenDato,
    CASE WHEN cd.Activo = 1 THEN '✅' ELSE '❌' END AS Activo
FROM CATALOGOS.DETALLES cd
WHERE cd.IdCatalogoMaestro = @IdCatalogoMaestro
ORDER BY cd.OrdenNivel;

PRINT '';

-- ============================================================================
-- 4. VERIFICAR VARIABLES OBLIGATORIAS
-- ============================================================================

PRINT '🔍 4. VERIFICANDO VARIABLES OBLIGATORIAS...';
PRINT '';

DECLARE @VariablesObligatorias TABLE (Variable VARCHAR(50));

INSERT INTO @VariablesObligatorias VALUES 
    ('@prmNombres'),
    ('@prmSoloNombres'),
    ('@prmSoloApellidos'),
    ('@prmIdentificacion'),
    ('@prmTipoIdentificacion'),
    ('@prmTipoIdentificacion2'),
    ('@prmFechaNacimiento'),
    ('@prmPlan'),
    ('@prmNPoliza'),
    ('@prmPrecio'),
    ('@prmCoberturas'),
    ('@imgxplan'),
    ('@prmTipoCuenta'),
    ('@prmNCuenta'),
    ('@directorio');

SELECT 
    vo.Variable,
    CASE 
        WHEN cd.CodigoDetalle IS NOT NULL THEN '✅ Existe'
        ELSE '❌ Falta'
    END AS Estado
FROM @VariablesObligatorias vo
LEFT JOIN CATALOGOS.DETALLES cd 
    ON vo.Variable = cd.CodigoDetalle 
    AND cd.IdCatalogoMaestro = @IdCatalogoMaestro
ORDER BY vo.Variable;

PRINT '';

DECLARE @VariablesFaltantes INT;

SELECT @VariablesFaltantes = COUNT(*)
FROM @VariablesObligatorias vo
LEFT JOIN CATALOGOS.DETALLES cd 
    ON vo.Variable = cd.CodigoDetalle 
    AND cd.IdCatalogoMaestro = @IdCatalogoMaestro
WHERE cd.CodigoDetalle IS NULL;

IF @VariablesFaltantes = 0
BEGIN
    PRINT '   ✅ TODAS las variables obligatorias están presentes.';
END
ELSE
BEGIN
    PRINT '   ❌ FALTAN ' + CAST(@VariablesFaltantes AS VARCHAR(10)) + ' variables obligatorias.';
END

PRINT '';

-- ============================================================================
-- 5. VERIFICAR QUE TODAS ESTÁN EN NIVEL 1
-- ============================================================================

PRINT '🔍 5. VERIFICANDO QUE TODAS LAS VARIABLES ESTÁN EN NIVEL 1...';
PRINT '';

SELECT 
    cd.Nivel,
    COUNT(*) AS CantidadVariables
FROM CATALOGOS.DETALLES cd
WHERE cd.IdCatalogoMaestro = @IdCatalogoMaestro
GROUP BY cd.Nivel;

DECLARE @NivelesIncorrectos INT;
SELECT @NivelesIncorrectos = COUNT(DISTINCT Nivel)
FROM CATALOGOS.DETALLES
WHERE IdCatalogoMaestro = @IdCatalogoMaestro
AND Nivel <> 1;

IF @NivelesIncorrectos = 0
BEGIN
    PRINT '   ✅ CORRECTO: Todas las variables están en Nivel 1.';
END
ELSE
BEGIN
    PRINT '   ⚠️  ADVERTENCIA: Hay variables en niveles diferentes a 1.';
END

PRINT '';

-- ============================================================================
-- 6. VERIFICAR DUPLICADOS
-- ============================================================================

PRINT '🔍 6. VERIFICANDO DUPLICADOS...';
PRINT '';

SELECT 
    CodigoDetalle AS Variable,
    COUNT(*) AS CantidadDuplicados
FROM CATALOGOS.DETALLES
WHERE IdCatalogoMaestro = @IdCatalogoMaestro
GROUP BY CodigoDetalle
HAVING COUNT(*) > 1;

IF @@ROWCOUNT = 0
BEGIN
    PRINT '   ✅ NO se encontraron variables duplicadas.';
    PRINT '';
END
ELSE
BEGIN
    PRINT '';
    PRINT '   ⚠️  Se encontraron variables duplicadas. Revisar tabla anterior.';
    PRINT '';
END

-- ============================================================================
-- 7. VERIFICAR ESTADOS ACTIVOS
-- ============================================================================

PRINT '🔍 7. VERIFICANDO ESTADOS ACTIVOS...';
PRINT '';

DECLARE @VariablesInactivas INT;

SELECT @VariablesInactivas = COUNT(*)
FROM CATALOGOS.DETALLES
WHERE IdCatalogoMaestro = @IdCatalogoMaestro
AND Activo = 0;

IF @VariablesInactivas = 0
BEGIN
    PRINT '   ✅ TODAS las variables están activas.';
END
ELSE
BEGIN
    PRINT '   ⚠️  Hay ' + CAST(@VariablesInactivas AS VARCHAR(10)) + ' variables INACTIVAS:';
    PRINT '';
    
    SELECT 
        CodigoDetalle AS Variable,
        Valor AS Descripcion
    FROM CATALOGOS.DETALLES
    WHERE IdCatalogoMaestro = @IdCatalogoMaestro
    AND Activo = 0
    ORDER BY OrdenNivel;
END

PRINT '';

-- ============================================================================
-- RESUMEN FINAL
-- ============================================================================

PRINT '============================================================================';
PRINT '📊 RESUMEN FINAL DE VERIFICACIÓN';
PRINT '============================================================================';
PRINT '';

DECLARE @EsValido BIT = 1;

-- Validar catálogo maestro
IF NOT EXISTS (SELECT 1 FROM CATALOGOS.MAESTROS WHERE Codigo = 'CERTIFICADOS')
BEGIN
    PRINT '❌ Catálogo maestro NO existe';
    SET @EsValido = 0;
END
ELSE
BEGIN
    PRINT '✅ Catálogo maestro existe';
END

-- Validar cantidad de detalles
IF @CantidadDetalles <> 16
BEGIN
    PRINT '⚠️  Cantidad de detalles: ' + CAST(@CantidadDetalles AS VARCHAR(10)) + ' (esperado: 16)';
    SET @EsValido = 0;
END
ELSE
BEGIN
    PRINT '✅ Cantidad de detalles: 16';
END

-- Validar variables obligatorias
IF @VariablesFaltantes <> 0
BEGIN
    PRINT '❌ Faltan ' + CAST(@VariablesFaltantes AS VARCHAR(10)) + ' variables obligatorias';
    SET @EsValido = 0;
END
ELSE
BEGIN
    PRINT '✅ Todas las variables obligatorias presentes';
END

-- Validar variables inactivas
IF @VariablesInactivas > 0
BEGIN
    PRINT '⚠️  Hay ' + CAST(@VariablesInactivas AS VARCHAR(10)) + ' variables inactivas';
END
ELSE
BEGIN
    PRINT '✅ Todas las variables están activas';
END

PRINT '';

IF @EsValido = 1
BEGIN
    PRINT '============================================================================';
    PRINT '✅✅✅ VERIFICACIÓN COMPLETADA: TODO CORRECTO ✅✅✅';
    PRINT '============================================================================';
    PRINT '';
    PRINT 'El catálogo de certificados está listo para usar en producción.';
END
ELSE
BEGIN
    PRINT '============================================================================';
    PRINT '⚠️⚠️⚠️  VERIFICACIÓN COMPLETADA: SE ENCONTRARON PROBLEMAS ⚠️⚠️⚠️';
    PRINT '============================================================================';
    PRINT '';
    PRINT 'Revise los mensajes anteriores y corrija los problemas antes de usar en producción.';
END

PRINT '';

SET NOCOUNT OFF;
GO

-- ============================================================================
-- FIN DEL SCRIPT
-- ============================================================================

