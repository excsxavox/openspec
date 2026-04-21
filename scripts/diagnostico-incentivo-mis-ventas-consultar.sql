/*
  Diagnóstico alineado con POST api/ventas/v1/incentivo-mis-ventas/consultar
  y con SaludSa.Ventas.Infraestructura/Repositorios/VentaRepositorio (CUB + FechaVenta).

  Ejemplo de log:
    FechaInicio=2025-07-01 ... FechaFin=2025-09-30 ...
    IdCompania / IdTenant (mismo GUID de compañía Ventas en tu caso)
    IdUsuarioVendedor (token → Ventas.IdVendedor)

  1) @IdCompania es obligatorio (GUID completo de Ventas).
  2) @IdVendedor es opcional: NULL = todas las ventas de la compañía en el rango (como consulta sin filtro por ejecutivo).
  3) Ajusta @FechaInicio y @FechaFinInclusive si tu consulta usa otro rango.
  4) Ejecuta cada bloque en SSMS / Azure Data Studio contra la BD de Ventas.

  Solo lectura: no hay INSERT/UPDATE/DELETE en tablas persistentes. Los únicos INSERT
  son a la variable de tabla @EstadosCompletado (memoria de sesión), equivalente a un IN (...) fijo.

  Rango de fechas: la API usa solo la parte fecha y fin exclusivo:
    FechaVenta >= @FechaInicio AND FechaVenta < día_siguiente(@FechaFinInclusive)
*/

DECLARE @IdCompania UNIQUEIDENTIFIER = NULL; -- obligatorio: idTenant / idCompania del JSON (GUID completo)
DECLARE @IdVendedor  UNIQUEIDENTIFIER = NULL; -- opcional: IdUsuario del token → Ventas.IdVendedor; NULL = no filtrar por vendedor

IF @IdCompania IS NULL
BEGIN
    THROW 50001, N'Asigna @IdCompania (UNIQUEIDENTIFIER) antes de ejecutar.', 1;
END;

DECLARE @FechaInicio        DATE = '2025-07-01';
DECLARE @FechaFinInclusive  DATE = '2025-09-30';
DECLARE @FechaFinExclusivo  DATE = DATEADD(DAY, 1, @FechaFinInclusive);

/* Estados "completado" (VentaConsultaHelper.IdsCatEstadoCompletado). Sin PRIMARY KEY:
   con collation CI, mayúsc./minúsc. del GUID son el mismo valor y chocaban en PK. */
DECLARE @EstadosCompletado TABLE (IdCatEstado NVARCHAR(100) NOT NULL);
INSERT INTO @EstadosCompletado (IdCatEstado) VALUES
    (N'COMPLETADO'),
    (N'87A8C705-9027-427A-8896-7FEF80AC75EB'),
    (N'87a8c705-9027-427a-8896-7fef80ac75eb');

-- ---------------------------------------------------------------------------
-- 1) Resumen: ventas completadas en la compañía y rango (opcional: solo un vendedor)
-- ---------------------------------------------------------------------------
SELECT
    COUNT(*) AS TotalVentas,
    SUM(CASE WHEN v.IdContratoAffinity IS NOT NULL AND v.IdContratoAffinity > 0 THEN 1 ELSE 0 END) AS ConContratoAffinity,
    SUM(CASE WHEN v.IdContratoAffinity IS NULL OR v.IdContratoAffinity <= 0 THEN 1 ELSE 0 END) AS SinContratoAffinity
FROM [Ventas].[Ventas] AS v
WHERE v.Activo = 1
  AND v.IdCompania = @IdCompania
  AND (@IdVendedor IS NULL OR v.IdVendedor = @IdVendedor)
  AND v.FechaVenta IS NOT NULL
  AND v.FechaVenta >= @FechaInicio
  AND v.FechaVenta < @FechaFinExclusivo
  AND EXISTS (SELECT 1 FROM @EstadosCompletado e WHERE e.IdCatEstado = v.IdCatEstado);

-- ---------------------------------------------------------------------------
-- 2) Por mes calendario (misma base que agrupa CUB por FechaVenta)
-- ---------------------------------------------------------------------------
SELECT
    YEAR(v.FechaVenta)  AS Anio,
    MONTH(v.FechaVenta) AS Mes,
    COUNT(*) AS CantidadVentas
FROM [Ventas].[Ventas] AS v
WHERE v.Activo = 1
  AND v.IdCompania = @IdCompania
  AND (@IdVendedor IS NULL OR v.IdVendedor = @IdVendedor)
  AND v.FechaVenta IS NOT NULL
  AND v.FechaVenta >= @FechaInicio
  AND v.FechaVenta < @FechaFinExclusivo
  AND EXISTS (SELECT 1 FROM @EstadosCompletado e WHERE e.IdCatEstado = v.IdCatEstado)
GROUP BY YEAR(v.FechaVenta), MONTH(v.FechaVenta)
ORDER BY Anio, Mes;

-- ---------------------------------------------------------------------------
-- 3) CUB: mismo join que ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync
--    TEMP_HIS_CUB_PRIMER_CUOTA.ID_CLIENTE_PLAN_PRODUCTO = Ventas.IdContratoAffinity
-- ---------------------------------------------------------------------------
SELECT
    COUNT(*) AS FilasUnionCub,
    COUNT(DISTINCT v.IdVentas) AS VentasDistintasConCub
FROM [Ventas].[Ventas] AS v
INNER JOIN [Ventas].[TEMP_HIS_CUB_PRIMER_CUOTA] AS c
    ON c.ID_CLIENTE_PLAN_PRODUCTO = v.IdContratoAffinity
WHERE v.Activo = 1
  AND v.IdCompania = @IdCompania
  AND (@IdVendedor IS NULL OR v.IdVendedor = @IdVendedor)
  AND v.IdContratoAffinity IS NOT NULL
  AND v.IdContratoAffinity > 0
  AND c.ID_CLIENTE_PLAN_PRODUCTO > 0
  AND v.FechaVenta IS NOT NULL
  AND v.FechaVenta >= @FechaInicio
  AND v.FechaVenta < @FechaFinExclusivo
  AND EXISTS (SELECT 1 FROM @EstadosCompletado e WHERE e.IdCatEstado = v.IdCatEstado);

-- Muestra (top) filas si el conteo anterior es 0: revisar contrato / tabla CUB
SELECT TOP (50)
    v.IdVentas,
    v.IdVendedor,
    v.FechaVenta,
    v.IdCatEstado,
    v.IdContratoAffinity,
    c.CMP_FECHA_PAGADA,
    c.ID_ESTADO_DE_PAGO
FROM [Ventas].[Ventas] AS v
LEFT JOIN [Ventas].[TEMP_HIS_CUB_PRIMER_CUOTA] AS c
    ON c.ID_CLIENTE_PLAN_PRODUCTO = v.IdContratoAffinity
WHERE v.Activo = 1
  AND v.IdCompania = @IdCompania
  AND (@IdVendedor IS NULL OR v.IdVendedor = @IdVendedor)
  AND v.FechaVenta IS NOT NULL
  AND v.FechaVenta >= @FechaInicio
  AND v.FechaVenta < @FechaFinExclusivo
  AND EXISTS (SELECT 1 FROM @EstadosCompletado e WHERE e.IdCatEstado = v.IdCatEstado)
ORDER BY v.FechaVenta DESC;

-- ---------------------------------------------------------------------------
-- 4) Zonificación en la compañía (si @IdVendedor es NULL: todos los usuarios activos)
-- ---------------------------------------------------------------------------
SELECT
    z.IdZonificacionVenta,
    z.IdLugar,
    z.IdUsuario,
    z.Activo,
    z.IdPerfil,
    z.CodigoPerfil
FROM [Ventas].[ZonificacionVenta] AS z
WHERE z.IdCompania = @IdCompania
  AND (@IdVendedor IS NULL OR z.IdUsuario = @IdVendedor)
  AND z.Activo = 1
ORDER BY z.IdUsuario, z.IdLugar;

-- ---------------------------------------------------------------------------
-- 5) Documentos con NumeroCertificado (pistas para fila puntos digitalizados / precarga)
--    Ventas en rango; si @IdVendedor es NULL, todas las de la compañía en el rango
-- ---------------------------------------------------------------------------
SELECT
    COUNT(DISTINCT d.IdVentas) AS VentasConDocumentoNumeroCertificado
FROM [Ventas].[Documentos] AS d
INNER JOIN [Ventas].[Ventas] AS v ON v.IdVentas = d.IdVentas
WHERE v.Activo = 1
  AND v.IdCompania = @IdCompania
  AND (@IdVendedor IS NULL OR v.IdVendedor = @IdVendedor)
  AND v.FechaVenta IS NOT NULL
  AND v.FechaVenta >= @FechaInicio
  AND v.FechaVenta < @FechaFinExclusivo
  AND EXISTS (SELECT 1 FROM @EstadosCompletado e WHERE e.IdCatEstado = v.IdCatEstado)
  AND d.Activo = 1
  AND NULLIF(LTRIM(RTRIM(d.NumeroCertificado)), N'') IS NOT NULL;
