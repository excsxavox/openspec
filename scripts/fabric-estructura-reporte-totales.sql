-- =============================================================================
-- Estructura en Fabric para comparar con el modelo C# (Reporte Totales)
-- Ejecutar en el SQL analytics endpoint de Microsoft Fabric (o SSMS conectado a Fabric).
-- Si las tablas están en un esquema distinto a dbo, ajustar TABLE_SCHEMA en el WHERE.
-- =============================================================================

-- 1) Columnas y tipos de sl_rp_hechos_contratos (entidad HechoContrato)
-- En C# los short? esperan smallint; si aquí sale varchar/nvarchar, causa el error de cast.
SELECT
    c.TABLE_SCHEMA,
    c.TABLE_NAME,
    c.COLUMN_NAME,
    c.DATA_TYPE,
    c.CHARACTER_MAXIMUM_LENGTH,
    c.ORDINAL_POSITION
FROM INFORMATION_SCHEMA.COLUMNS c
WHERE c.TABLE_NAME = N'sl_rp_hechos_contratos'
ORDER BY c.TABLE_SCHEMA, c.TABLE_NAME, c.ORDINAL_POSITION;

-- 2) Solo columnas que en C# son short? (candidatas al error String -> Int16)
-- Comparar: en BD deberían ser smallint; si son varchar/nvarchar, hay que converter o cambiar tipo.
SELECT
    c.TABLE_SCHEMA,
    c.TABLE_NAME,
    c.COLUMN_NAME,
    c.DATA_TYPE,
    c.CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS c
WHERE c.TABLE_NAME = N'sl_rp_hechos_contratos'
  AND c.COLUMN_NAME IN (
      N'ID_VENDEDOR',      -- short? IdVendedor
      N'ID_SPONSOR',      -- short? IdSponsor
      N'ID_SUCURSAL',     -- short? IdSucursal
      N'NACIONALIDAD_TITULAR',  -- short? NacionalidadTitular
      N'ID_GRUPO_PRODUCTO',    -- short? IdGrupoProducto
      N'ID_PRIMER_PAGO',  -- short? IdPrimerPago
      N'ID_FORMA_PAGO',   -- short? IdFormaPago
      N'ID_TIPO_CUENTA',  -- short? IdTipoCuenta
      N'ESTADO_DIGITALIZACION' -- short? EstadoDigitalizacion
  )
ORDER BY c.COLUMN_NAME;

-- 3) Estructura de tablas del JOIN del reporte totales (todas las usadas en la consulta)
SELECT
    c.TABLE_SCHEMA,
    c.TABLE_NAME,
    c.COLUMN_NAME,
    c.DATA_TYPE,
    c.CHARACTER_MAXIMUM_LENGTH,
    c.ORDINAL_POSITION
FROM INFORMATION_SCHEMA.COLUMNS c
WHERE c.TABLE_NAME IN (
    N'sl_rp_hechos_contratos',
    N'sl_rp_metricas_pagos',
    N'sl_rp_metricas_servicio',
    N'sl_rp_metricas_devolucion'
)
ORDER BY c.TABLE_NAME, c.ORDINAL_POSITION;

-- 4) Resumen por tabla (conteo de columnas por tipo) para ver si hay tipos “raros”
SELECT
    TABLE_SCHEMA,
    TABLE_NAME,
    DATA_TYPE,
    COUNT(*) AS CantidadColumnas
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME IN (
    N'sl_rp_hechos_contratos',
    N'sl_rp_metricas_pagos',
    N'sl_rp_metricas_servicio',
    N'sl_rp_metricas_devolucion'
)
GROUP BY TABLE_SCHEMA, TABLE_NAME, DATA_TYPE
ORDER BY TABLE_NAME, DATA_TYPE;

-- 5) Alternativa con sys.columns (si INFORMATION_SCHEMA no está disponible o quieres más detalle)
-- Descomenta y ajusta el nombre del esquema si aplica:
/*
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    c.name AS ColumnName,
    ty.name AS DataTypeName,
    c.max_length,
    c.precision,
    c.scale
FROM sys.columns c
JOIN sys.types ty ON c.user_type_id = ty.user_type_id
JOIN sys.tables t ON c.object_id = t.object_id
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.name IN (
    N'sl_rp_hechos_contratos',
    N'sl_rp_metricas_pagos',
    N'sl_rp_metricas_servicio',
    N'sl_rp_metricas_devolucion'
)
ORDER BY t.name, c.column_id;
*/
