/*

  Referencia para validar totales de Detalle de Pagos (sl_rp_liquidacion_detalle_pago_producto)

  alineada con la API (FechaHelper + DetallePagosRepositorio).



  IMPORTANTE — Los números solo coinciden si el WHERE usa LAS MISMAS FECHAS que la petición a la API.

  - Ejemplo A: un mes calendario completo (marzo 2025) → @FechaDesde = '2025-03-01', @FechaHastaExclusiva = '2025-04-01'.

  - Ejemplo B: rango largo en UI (ej. 19/03/2024 – 19/03/2026) → @FechaDesde = '2024-03-19', @FechaHastaExclusiva = '2026-03-20'.
    En ese caso los totales serán del orden de ~385k registros (depende de ID_SPONSOR y datos en Fabric).



  Semántica de fechas (API Detalle de Pagos = FechaHelper.CalcularFechaHastaExclusivaDetallePagos):

  - Desde: CMP_FECHA_PAGADA >= @FechaDesde (00:00 de ese día).

  - La UI a veces muestra «01/03/2025 – 01/04/2025»: el 01/04 es el primer día FUERA del rango (como este script con @FechaHastaExclusiva = 2025-04-01).

  - Si en la UI el «hasta» es el último día INCLUSIVE (ej. 31/03/2025 o 19/03/2026), la API usa el día siguiente como exclusivo (equivalente a < 2025-04-01 o < 2026-03-20).

    Ej. marzo 2025 (pantalla hasta 01/04):  desde 2025-03-01, exclusivo 2025-04-01.

    Ej. hasta 19/03/2026 inclusive:         exclusivo 2026-03-20.



  Ajusta solo las dos variables debajo; el SELECT de agregados no cambia.

*/



DECLARE @FechaDesde date = '2025-03-01';

DECLARE @FechaHastaExclusiva date = '2025-04-01'; /* primer día que NO entra (ej. abril = cierra marzo) */



/* Otro ejemplo (rango tipo UI 19/03/2024 – 19/03/2026):

DECLARE @FechaDesde date = '2024-03-19';

DECLARE @FechaHastaExclusiva date = '2026-03-20';

*/



SELECT

    COUNT(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN PAG.ID_PAGO_CUOTA END) AS TOT_PER_NUM_COB,

    SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN PAG.CMP_MONTO END) AS TOT_PER_VAL,

    SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'C' THEN 1 ELSE 0 END END) AS TOT_CTAS_NUM_COB,

    SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'C' THEN PAG.CMP_MONTO ELSE 0 END END) AS TOT_CTAS_VAL,

    SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T' THEN 1 ELSE 0 END END) AS TOT_TARJ_NUM_COB,

    SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T' THEN PAG.CMP_MONTO ELSE 0 END END) AS TOT_TARJ_VAL,

    SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T'

        THEN ROUND(CAST(PAG.CMP_VALOR_RETENCION AS DECIMAL(18, 4)), 2) ELSE 0 END END) AS TOT_IMP_VAL,

    SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T' THEN PAG.CMP_MONTO ELSE 0 END END)

        - SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T'

            THEN ROUND(CAST(PAG.CMP_VALOR_RETENCION AS DECIMAL(18, 4)), 2) ELSE 0 END END) AS PRIM_TAR_TOT_VAL,

    COUNT(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 64 THEN PAG.ID_PAGO_CUOTA END) AS TOT_DEV_NUM_COB,

    COALESCE(-SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 64 THEN PAG.CMP_MONTO END), 0) AS TOT_DEV_VAL

FROM sl_rp_liquidacion_detalle_pago_producto AS PAG

WHERE PAG.ID_SPONSOR = 9

  AND PAG.CMP_FECHA_PAGADA IS NOT NULL

  AND PAG.CMP_FECHA_PAGADA >= @FechaDesde

  AND PAG.CMP_FECHA_PAGADA < @FechaHastaExclusiva;



/*

  Si CMP_FECHA_PAGADA es VARCHAR con formatos no ISO, sustituir las dos últimas líneas del WHERE por, p. ej.:

    AND TRY_CONVERT(datetime2, PAG.CMP_FECHA_PAGADA, 126) >= @FechaDesde

    AND TRY_CONVERT(datetime2, PAG.CMP_FECHA_PAGADA, 126) < @FechaHastaExclusiva;

*/


