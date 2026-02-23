-- ============================================================================
-- Script para probar Reporte Totales en el Data Lake (Microsoft Fabric)
-- Filtros del payload: fechaDesde, fechaHasta, tipoFecha=1, sponsors, grupoProducto, region
--
-- Payload usado:
--   fechaDesde: "21/02/2024"
--   fechaHasta: "21/02/2026"
--   tipoFecha: 1 (FechaVenta = CMP_FECHA_VENTA)
--   sponsors: ["9"]
--   grupoProducto: ["13", "3", "39", "46"]
--   region: ["763", "144", "143", "141", "142", "145"]
-- ============================================================================

-- Configuración de fechas (tipoFecha=1 -> FechaVenta)
-- Fecha hasta exclusiva: 21/02/2026 + 1 día = 22/02/2026
DECLARE @FechaDesde DATE = '2024-02-21';
DECLARE @FechaHastaExclusiva DATE = '2026-02-22';

-- Consulta Reporte Totales con los mismos filtros que el endpoint
SELECT 
    -- Datos Identificación
    HECHOS.TIPO_IDENTIFICACION,
    HECHOS.IDENTIFICACION_TITULAR,
    HECHOS.NOMBRE_TITULAR,
    HECHOS.NUMERO_CERTIFICADO,
    HECHOS.NACIONALIDAD_TITULAR,
    '' AS FORMA_PAGO,
    
    -- Datos Comerciales
    HECHOS.ID_SUCURSAL,
    HECHOS.SUCURSAL,
    HECHOS.IDENTIFICACION_VENDEDOR,
    HECHOS.NOMBRE_VENDEDOR,
    HECHOS.CARGO_VENDEDOR,

    -- Métricas Financieras
    COALESCE(PAGOS.CUOTAS_COBRADAS, 0) AS CUOTAS_COBRADAS,
    COALESCE(PAGOS.CUOTAS_DEVUELTAS, 0) AS CUOTAS_DEVUELTAS,
    PAGOS.FECHA_REAL_PRIMER_PAGO, 
    PAGOS.FECHA_REAL_ULTIMO_PAGO,
    
    -- Estados y Fechas
    HECHOS.ESTADO,
    COALESCE(SERV.NUM_CITAS, 0) AS NUM_CITAS,
    COALESCE(SERV.NUM_QUEJAS, 0) AS NUM_QUEJAS,
    HECHOS.FECHA_COBERTURA_DESDE,
    HECHOS.FECHA_COBERTURA_HASTA,
    HECHOS.FECHA_CANCELACION,
    HECHOS.MOTIVO_CANCELACION,
    
    -- Información Adicional
    HECHOS.TIPO_VENTA,
    HECHOS.IDENTIFICACION_CONTRATANTE,
    HECHOS.NOMBRE_CONTRATANTE,
    
    -- Producto/Plan
    HECHOS.PRODUCTO,
    HECHOS.[PLAN],
    HECHOS.FECHA_ACTIVACION_PLAN,

    -- Otros
    HECHOS.FECHA_DIGITALIZACION,
    DEV.VALORES_DEVUELTOS,
    DEV.ULTIMA_FECHA_DEVOLUCION,
    
    -- Para verificación
    HECHOS.CMP_FECHA_VENTA,
    HECHOS.ID_SPONSOR,
    HECHOS.SPONSOR,
    HECHOS.ID_GRUPO_PRODUCTO,
    HECHOS.GRUPO_PRODUCTO,
    HECHOS.ID_JSON

FROM sl_rp_hechos_contratos HECHOS
LEFT JOIN sl_rp_metricas_pagos PAGOS 
    ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = PAGOS.ID_CLIENTE_PLAN_PRODUCTO
LEFT JOIN sl_rp_metricas_servicio SERV 
    ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = SERV.ID_CLIENTE_PLAN_PRODUCTO
LEFT JOIN sl_rp_metricas_devolucion DEV 
    ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = DEV.ID_CLIENTE_PLAN_PRODUCTO

WHERE 
    -- tipoFecha=1: Filtro por FechaVenta (CMP_FECHA_VENTA)
    HECHOS.CMP_FECHA_VENTA >= @FechaDesde
    AND HECHOS.CMP_FECHA_VENTA < @FechaHastaExclusiva

    -- sponsors: ["9"]
    AND HECHOS.ID_SPONSOR = 9

    -- grupoProducto: ["13", "3", "39", "46"]
    AND HECHOS.ID_GRUPO_PRODUCTO IN (13, 3, 39, 46)

    -- region: ["763", "144", "143", "141", "142", "145"]
    -- ID_JSON puede tener formato {"region":"144",...} o similar
    -- Se aplica condición OR (registro si coincide con alguna región)
    AND (
        (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"763"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"144"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"143"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"141"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"142"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"145"%')
    )

ORDER BY HECHOS.FECHA_COBERTURA_DESDE DESC;

-- ============================================================================
-- Opción 2: Solo conteo (para validar rápidamente)
-- ============================================================================
/*
SELECT COUNT(*) AS TotalRegistros
FROM sl_rp_hechos_contratos HECHOS
WHERE 
    HECHOS.CMP_FECHA_VENTA >= '2024-02-21'
    AND HECHOS.CMP_FECHA_VENTA < '2026-02-22'
    AND HECHOS.ID_SPONSOR = 9
    AND HECHOS.ID_GRUPO_PRODUCTO IN (13, 3, 39, 46)
    AND (
        (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"763"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"144"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"143"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"141"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"142"%')
        OR (HECHOS.ID_JSON IS NOT NULL AND HECHOS.ID_JSON LIKE N'%"region":%"145"%')
    );
*/

-- ============================================================================
-- Notas:
-- - [PLAN] se usa entre corchetes porque PLAN es palabra reservada en T-SQL.
-- - El patrón LIKE para region sigue FiltrosDinamicosHelper: %"region":%"valor"%
-- - Si el formato de ID_JSON difiere (ej. region con minúsculas o sin comillas),
--   ajustar los patrones LIKE según el esquema real de tus datos.
-- ============================================================================
