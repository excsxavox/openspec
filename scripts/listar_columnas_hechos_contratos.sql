-- ============================================================================
-- Script para listar columnas de sl_rp_hechos_contratos (Microsoft Fabric/SQL)
-- Ejecutar contra el endpoint del Data Lake/Data Warehouse para ver el esquema actual.
--
-- Uso:
-- 1. Conectar a la base de datos (Fabric Warehouse / Synapse)
-- 2. Ejecutar la Opción 1 para ver las columnas
-- 3. Comparar con HechoContrato.cs y ajustar entidad/proyección
--
-- Archivo entidad: src\saludsa-reportes-api\SaludSa.Reportes.Infraestructura\Entidades\HechoContrato.cs
-- ============================================================================

-- Opción 1: INFORMATION_SCHEMA.COLUMNS (estándar T-SQL)
SELECT 
    COLUMN_NAME AS NombreColumna,
    DATA_TYPE AS TipoDato,
    CHARACTER_MAXIMUM_LENGTH AS LongitudMax,
    IS_NULLABLE AS PermiteNull,
    ORDINAL_POSITION AS Orden
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'sl_rp_hechos_contratos'
ORDER BY ORDINAL_POSITION;

-- ============================================================================
-- Opción 2: sys.columns (más detalle, si INFORMATION_SCHEMA no existe)
-- ============================================================================
/*
SELECT 
    c.name AS NombreColumna,
    t.name AS TipoDato,
    c.max_length AS LongitudMax,
    c.is_nullable AS PermiteNull,
    c.column_id AS Orden
FROM sys.columns c
JOIN sys.types t ON c.user_type_id = t.user_type_id
JOIN sys.tables tab ON c.object_id = tab.object_id
WHERE tab.name = 'sl_rp_hechos_contratos'
ORDER BY c.column_id;
*/

-- ============================================================================
-- Opción 3: Obtener una fila de muestra para validar columnas
-- (descomenta si la tabla tiene datos y quieres ver valores de ejemplo)
-- ============================================================================
/*
SELECT TOP 1 *
FROM sl_rp_hechos_contratos;
*/

-- ============================================================================
-- Referencia para actualizar HechoContrato.cs
-- SQL -> C#: int/bigint/smallint -> int?/long?/short?
--            varchar/nvarchar -> string?
--            datetime/date/datetime2 -> DateTime?
--            decimal/numeric -> decimal?
-- Ejemplo: [Column("NOMBRE_COLUMNA")] public string? NombrePropiedad { get; set; }
--
-- NOTA: NACIONALIDAD_TITULAR es smallint (código), no varchar.
--       ID_GRUPO_PRODUCTO es smallint.
--       La tabla NO tiene ID_PLAN_PRODUCTO; usa ID_PLAN.
-- ============================================================================
