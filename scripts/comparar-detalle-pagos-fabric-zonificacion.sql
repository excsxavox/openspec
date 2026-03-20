/*
  Cómo alinear totales Detalle de Pagos (API) vs Microsoft Fabric / SQL

  La API filtra sobre sl_rp_liquidacion_detalle_pago_producto:
    - ID_SPONSOR (lista sponsors)
    - CMP_FECHA_PAGADA (rango; FechaDesde = 00:00:00 del día, FechaHasta = día inclusive vía límite exclusivo)
    - ID_JSON con LIKE (zonificación), SOLO si mandas filtros con valores.

  ZONA / SUCURSAL / AGENCIA VACÍOS
  --------------------------------
  Si Zona, Sucursal y Agencia son null o listas vacías, y FiltrosDinamicos no trae claves con valores,
  la API NO aplica ningún filtro sobre ID_JSON. En ese caso tu SQL en Fabric debe ser solo:
    WHERE ID_SPONSOR IN (...)
      AND CMP_FECHA_PAGADA >= ...
      AND CMP_FECHA_PAGADA < ...
  (igual que referencia-totales-detalle-pagos-fabric.sql)

  CÓMO VER QUÉ MANDA EL FRONT
  ---------------------------
  En el navegador: pestaña Red → request de consultar/totales detalle pagos → cuerpo JSON.
  Revisa: sponsors, zona, sucursal, agencia y cualquier campo extra (van a FiltrosDinamicos).

  DIAGNÓSTICO: filas sin ID_JSON (no matchean si en el futuro filtras por JSON)
  ---------------------------------------------------------------------------
*/

DECLARE @IdSponsor INT = 9;
DECLARE @FechaDesde DATE = '2024-03-19';
-- Ojo: en la API, si el usuario elige "hasta" 19/03/2026, el límite exclusivo suele ser 20/03/2026 00:00 (incluye todo el 19/03/2026).
-- Un SQL con CMP_FECHA_PAGADA < '2026-03-19' NO incluye el día 19/03/2026. Iguala este valor al límite que uses en tu query de totales.
DECLARE @FechaHastaExclusiva DATE = '2026-03-20';

SELECT
    COUNT(*) AS total_filas,
    SUM(CASE WHEN ID_JSON IS NULL OR LTRIM(RTRIM(CAST(ID_JSON AS NVARCHAR(MAX)))) = N'' THEN 1 ELSE 0 END) AS filas_sin_id_json,
    SUM(CASE WHEN ID_ESTADO_DE_PAGO = 6 AND MEDIO_DE_PAGO = N'T' AND (CMP_VALOR_RETENCION IS NULL) THEN 1 ELSE 0 END) AS tarjeta_cobrada_retencion_null
FROM sl_rp_liquidacion_detalle_pago_producto
WHERE ID_SPONSOR = @IdSponsor
  AND CMP_FECHA_PAGADA >= @FechaDesde
  AND CMP_FECHA_PAGADA < @FechaHastaExclusiva;

/*
  EJEMPLO: replicar UNA zona (id = 11) como la API (LIKE sobre ID_JSON)
  La API usa varios patrones OR; con uno suele bastar para pruebas. Zona y region son alias:
*/

DECLARE @ZonaId NVARCHAR(32) = N'11';

SELECT COUNT(*) AS total_con_zona_11
FROM sl_rp_liquidacion_detalle_pago_producto
WHERE ID_SPONSOR = @IdSponsor
  AND CMP_FECHA_PAGADA >= @FechaDesde
  AND CMP_FECHA_PAGADA < @FechaHastaExclusiva
  AND ID_JSON IS NOT NULL
  AND (
        ID_JSON LIKE N'%"zona": "' + @ZonaId + N'"%'
     OR ID_JSON LIKE N'%"zona":"' + @ZonaId + N'"%'
     OR ID_JSON LIKE N'%"region": "' + @ZonaId + N'"%'
     OR ID_JSON LIKE N'%"region":"' + @ZonaId + N'"%'
      );

/*
  Si total_con_zona_11 < total_filas del primer SELECT, al añadir zona en Fabric debes usar el bloque AND (...).
  Si en la API no envías zona, NO añadas ese bloque: compara contra el primer agregado sin filtro JSON.

  NOTA: En lakehouse el tipo de CMP_FECHA_PAGADA puede ser string; las comparaciones pueden requerir CAST:
    TRY_CAST(CMP_FECHA_PAGADA AS DATE) >= @FechaDesde
*/

/*
  ---------------------------------------------------------------------------
  Si "las fechas y el sponsor son iguales" y sin zona pero el COUNT no cuadra:
  ---------------------------------------------------------------------------
  1) Activa logs Debug de la API y llama a totales: busca el mensaje
     "Totales detalle pagos: criterios tras filtros". Ahí verás los ISO exactos
     de FechaDesde, FechaHastaExclusiva, sponsors y TODAS las claves de FiltrosDinamicos.
     Cualquier clave extra (p. ej. region, asesor) implica LIKE sobre ID_JSON en la API
     aunque en pantalla no veas "zona".

  2) Ejecuta el bloque siguiente: misma semántica que la API (fecha NOT NULL + rango datetime2).
     Si total_api_match difiere de total_filas del SELECT anterior, el tipo/cast de la fecha
     en Fabric no coincide con el primer query.
*/

DECLARE @DesdeApi DATETIME2 = '2024-03-19T00:00:00';
DECLARE @HastaExclusivoApi DATETIME2 = '2026-03-20T00:00:00';

SELECT COUNT(*) AS total_api_match
FROM sl_rp_liquidacion_detalle_pago_producto
WHERE ID_SPONSOR = @IdSponsor
  AND CMP_FECHA_PAGADA IS NOT NULL
  AND TRY_CAST(CMP_FECHA_PAGADA AS DATETIME2) >= @DesdeApi
  AND TRY_CAST(CMP_FECHA_PAGADA AS DATETIME2) < @HastaExclusivoApi;

SELECT COUNT(*) AS filas_fecha_no_convertible_mismo_sponsor
FROM sl_rp_liquidacion_detalle_pago_producto
WHERE ID_SPONSOR = @IdSponsor
  AND (CMP_FECHA_PAGADA IS NULL OR TRY_CAST(CMP_FECHA_PAGADA AS DATETIME2) IS NULL);

/*
  Ajusta @DesdeApi y @HastaExclusivoApi a los valores que muestre el log Debug de la API
  (FechaDesdeIso y FechaHastaExclusivaIso) para comparación 1:1.
*/
