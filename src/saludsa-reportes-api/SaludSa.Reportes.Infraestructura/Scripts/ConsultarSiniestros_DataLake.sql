-- =============================================================================
-- Script para validar en el Data Lake (Fabric) la consulta de Reporte Siniestros
-- Ejecutar en el MISMO lakehouse que usa la API (Fabric:Database en appsettings).
-- Si aquí devuelve filas y la API devuelve 0: revisar que la API use el mismo
-- Fabric:Server y Fabric:Database (GET .../api/reportes/v1/salud/configuracion-fabric)
-- y que el Service Principal (ClientId) tenga permisos de lectura en el lakehouse.
-- =============================================================================

-- Parámetros (los mismos que envió la API según el log)
DECLARE @fechaDesde       date = '2020-03-03';
DECLARE @fechaHastaExclusiva date = '2026-03-04';
DECLARE @idSponsor        smallint = 9;
DECLARE @idGruposProducto smallint = 13;  -- Ejemplo: puedes repetir para 3, 39, 46
DECLARE @estadosSiniestro nvarchar(4000) = N'10,14,8,7,5,12,11,9,4,2,13,6,3,1'; -- 14 valores

-- Ajustar esquema/tabla si tu lakehouse usa otro nombre
-- FROM [dev_lakehouse_reporting].[dbo].[sl_rp_siniestros]
-- FROM [dbo].[sl_rp_siniestros]

-- -----------------------------------------------------------------------------
-- 1) Conteo total en la tabla (sin filtros) – para ver si hay datos
-- -----------------------------------------------------------------------------
SELECT COUNT(*) AS TotalEnTabla
FROM [dbo].[sl_rp_siniestros];

-- -----------------------------------------------------------------------------
-- 2) Conteo solo por rango de fechas
-- -----------------------------------------------------------------------------
SELECT COUNT(*) AS TotalConRangoFechas
FROM [dbo].[sl_rp_siniestros] AS [s]
WHERE [s].[FECHA_SINIESTRO] IS NOT NULL
  AND [s].[FECHA_SINIESTRO] >= @fechaDesde
  AND [s].[FECHA_SINIESTRO] < @fechaHastaExclusiva;

-- -----------------------------------------------------------------------------
-- 3) Conteo por sponsor (ID_SPONSOR = 9)
-- -----------------------------------------------------------------------------
SELECT COUNT(*) AS TotalConSponsor9
FROM [dbo].[sl_rp_siniestros] AS [s]
WHERE [s].[FECHA_SINIESTRO] IS NOT NULL
  AND [s].[FECHA_SINIESTRO] >= @fechaDesde
  AND [s].[FECHA_SINIESTRO] < @fechaHastaExclusiva
  AND [s].[ID_SPONSOR] IS NOT NULL
  AND [s].[ID_SPONSOR] = @idSponsor;

-- -----------------------------------------------------------------------------
-- 4) Conteo por grupos de producto (13, 3, 39, 46)
-- -----------------------------------------------------------------------------
SELECT COUNT(*) AS TotalConGruposProducto
FROM [dbo].[sl_rp_siniestros] AS [s]
WHERE [s].[FECHA_SINIESTRO] IS NOT NULL
  AND [s].[FECHA_SINIESTRO] >= @fechaDesde
  AND [s].[FECHA_SINIESTRO] < @fechaHastaExclusiva
  AND [s].[ID_SPONSOR] IS NOT NULL
  AND [s].[ID_SPONSOR] = @idSponsor
  AND [s].[ID_GRUPO_PRODUCTO] IS NOT NULL
  AND [s].[ID_GRUPO_PRODUCTO] IN (13, 3, 39, 46);

-- -----------------------------------------------------------------------------
-- 5) Consulta completa (igual que la API: fechas + sponsor + grupos + estado)
--    La API filtra ESTADO_SINIESTRO con CHARINDEX( valor, [s].ESTADO_SINIESTRO ) > 0
--    para cada uno de: '10','14','8','7','5','12','11','9','4','2','13','6','3','1'
-- -----------------------------------------------------------------------------
SELECT COUNT(*) AS TotalConsultaCompleta
FROM [dbo].[sl_rp_siniestros] AS [s]
WHERE [s].[FECHA_SINIESTRO] IS NOT NULL
  AND [s].[FECHA_SINIESTRO] >= @fechaDesde
  AND [s].[FECHA_SINIESTRO] < @fechaHastaExclusiva
  AND [s].[ID_SPONSOR] IS NOT NULL
  AND [s].[ID_SPONSOR] = 9
  AND [s].[ID_GRUPO_PRODUCTO] IS NOT NULL
  AND [s].[ID_GRUPO_PRODUCTO] IN (13, 3, 39, 46)
  AND [s].[ESTADO_SINIESTRO] IS NOT NULL
  AND (
      CHARINDEX(N'10', [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'14', [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'8',  [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'7',  [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'5',  [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'12', [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'11', [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'9',  [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'4',  [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'2',  [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'13', [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'6',  [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'3',  [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'1',  [s].[ESTADO_SINIESTRO]) > 0
  );

-- -----------------------------------------------------------------------------
-- 6) Muestra de valores distintos de ESTADO_SINIESTRO e ID_ESTADO_SINIESTRO
--    (por si el filtro por texto no coincide con cómo está guardado)
-- -----------------------------------------------------------------------------
SELECT DISTINCT
       [ESTADO_SINIESTRO],
       [ID_ESTADO_SINIESTRO],
       COUNT(*) AS Cantidad
FROM [dbo].[sl_rp_siniestros]
WHERE [FECHA_SINIESTRO] IS NOT NULL
  AND [FECHA_SINIESTRO] >= @fechaDesde
  AND [FECHA_SINIESTRO] < @fechaHastaExclusiva
  AND [ID_SPONSOR] = 9
  AND [ID_GRUPO_PRODUCTO] IN (13, 3, 39, 46)
GROUP BY [ESTADO_SINIESTRO], [ID_ESTADO_SINIESTRO]
ORDER BY [ESTADO_SINIESTRO];

-- -----------------------------------------------------------------------------
-- 7) Primeros 10 registros (misma consulta que la API, con ORDER y TOP)
-- -----------------------------------------------------------------------------
SELECT TOP (10)
       [s].[NUMERO_SINIESTRO],
       [s].[ID_SPONSOR],
       [s].[SPONSOR],
       [s].[FECHA_SINIESTRO],
       [s].[ESTADO_SINIESTRO],
       [s].[ID_ESTADO_SINIESTRO],
       [s].[ID_GRUPO_PRODUCTO],
       [s].[GRUPO_PRODUCTO]
FROM [dbo].[sl_rp_siniestros] AS [s]
WHERE [s].[FECHA_SINIESTRO] IS NOT NULL
  AND [s].[FECHA_SINIESTRO] >= @fechaDesde
  AND [s].[FECHA_SINIESTRO] < @fechaHastaExclusiva
  AND [s].[ID_SPONSOR] IS NOT NULL
  AND [s].[ID_SPONSOR] = 9
  AND [s].[ID_GRUPO_PRODUCTO] IS NOT NULL
  AND [s].[ID_GRUPO_PRODUCTO] IN (13, 3, 39, 46)
  AND [s].[ESTADO_SINIESTRO] IS NOT NULL
  AND (
      CHARINDEX(N'10', [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'14', [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'8',  [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'7',  [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'5',  [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'12', [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'11', [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'9',  [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'4',  [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'2',  [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'13', [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'6',  [s].[ESTADO_SINIESTRO]) > 0
   OR CHARINDEX(N'3',  [s].[ESTADO_SINIESTRO]) > 0 OR CHARINDEX(N'1',  [s].[ESTADO_SINIESTRO]) > 0
  )
ORDER BY COALESCE([s].[FECHA_SINIESTRO], [s].[FECHA_NOTIFICACION_SINIESTRO], '0001-01-01') DESC;
