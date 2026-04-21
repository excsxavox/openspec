/*
  Diagnóstico: por qué «Meta agencia en PUNTOS» (META_AGENCIA_PUNTOS) sale 0 en la API
  aunque haya filas en Incentivos.

  La API usa:
    1) ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync
       → Incentivos.IncentivoParametros (sin pasar por IncentivoParametroIncentivo)
       → Parametro = MetaPuntosGerenteNivel1 y (Tipo/TipoParametro) = PRESUPUESTO o PUNTO (CI)
       → Vigencia solapada con el rango [FechaInicio, FechaFin] del periodo.

    2) Respaldo: ObtenerParametrosPorCodigoIncentivoAsync('IncentivosPorAgencia', ...)
       → Incentivo.Codigo = IncentivosPorAgencia + vínculo IncentivoParametroIncentivo
       → Cada fila debe cumplir:
            Tipo = 'PLANES_HUNTER'
            O (VigenciaDesde <= @FechaVigenciaFin Y (VigenciaHasta IS NULL O VigenciaHasta >= @FechaVigenciaFin))
          (@FechaVigenciaFin = FechaFin del JSON, p. ej. último día del trimestre).

  Si los parámetros tienen vigencia que no incluye el ÚLTIMO día del periodo (p. ej. VigenciaHasta = 31-may
  y la API usa FechaFin = 30-jun), el respaldo devuelve 0 filas aunque existan datos «cerca».

  Solo lectura. Ajusta @IdCompania y fechas como en tu llamada POST incentivo-mis-ventas/consultar.

  Si TODAS las cuadrículas salen vacías: el problema casi nunca es la vigencia, sino
  @IdCompania distinto al guardado en Incentivos, o estás en otra base de datos.
  Ejecuta el bloque tras GO al final (sin variables) para ver qué IdCompania y Codigo existen.
*/

DECLARE @IdCompania UNIQUEIDENTIFIER = NULL; -- obligatorio: mismo GUID que Ventas.IdCompania / log IdCompania

IF @IdCompania IS NULL
BEGIN
    THROW 50001, N'Asigna @IdCompania (UNIQUEIDENTIFIER).', 1;
END;

/* Misma vigencia que la API: DateOnly.FromDateTime(FechaFin) */
DECLARE @FechaVigenciaFin DATE = '2025-06-30';

/* Rango del periodo (DateOnly) como en AplicarMetaPuntosGerenteNivel1InternacionalSiAplicaAsync */
DECLARE @FechaInicioRango DATE = '2025-04-01';
DECLARE @FechaFinRango   DATE = '2025-06-30';

DECLARE @CodigoIncentivo NVARCHAR(50) = N'IncentivosPorAgencia';
DECLARE @NombreParametroMeta NVARCHAR(200) = N'MetaPuntosGerenteNivel1';
DECLARE @TipoPlanesHunter  NVARCHAR(50)  = N'PLANES_HUNTER';

-- ---------------------------------------------------------------------------
-- 1) ¿Existe el incentivo por código y compañía?
-- ---------------------------------------------------------------------------
SELECT
    i.IdIncentivo,
    i.Codigo,
    i.IdCompania,
    i.Activo,
    i.FechaEliminacion
FROM [Incentivos].[Incentivo] AS i
WHERE i.Codigo = @CodigoIncentivo
  AND i.IdCompania = @IdCompania
  AND i.Activo = 1
  AND i.FechaEliminacion IS NULL;

-- ---------------------------------------------------------------------------
-- 2) Parámetros VINCULADOS a ese incentivo (misma lógica que ObtenerParametrosPorCodigoIncentivoAsync)
--    y si pasan el filtro de vigencia / PLANES_HUNTER
-- ---------------------------------------------------------------------------
SELECT
    p.IdIncentivoParametros,
    p.Parametro,
    p.Valor,
    p.Tipo,
    p.TipoParametro,
    p.VigenciaDesde,
    p.VigenciaHasta,
    p.IdCompania AS IdCompaniaParametro,
    p.Activo,
    p.FechaEliminacion,
    CASE
        WHEN p.Tipo = @TipoPlanesHunter THEN N'SI (Tipo=PLANES_HUNTER, ignora vigencia en esta rama)'
        WHEN p.VigenciaDesde <= @FechaVigenciaFin
             AND (p.VigenciaHasta IS NULL OR p.VigenciaHasta >= @FechaVigenciaFin)
        THEN N'SI (vigencia cubre @FechaVigenciaFin)'
        ELSE N'NO (excluido por vigencia respecto a FechaFin periodo)'
    END AS PasaFiltroApi,
    CASE
        WHEN UPPER(LTRIM(RTRIM(p.Parametro))) = UPPER(LTRIM(RTRIM(@NombreParametroMeta))) THEN N'SI'
        ELSE N'—'
    END AS EsMetaPuntosGerenteNivel1
FROM [Incentivos].[Incentivo] AS i
INNER JOIN [Incentivos].[IncentivoParametroIncentivo] AS v
    ON v.IdIncentivo = i.IdIncentivo
INNER JOIN [Incentivos].[IncentivoParametros] AS p
    ON p.IdIncentivoParametros = v.IdIncentivoParametros
WHERE i.Codigo = @CodigoIncentivo
  AND i.IdCompania = @IdCompania
  AND i.Activo = 1
  AND i.FechaEliminacion IS NULL
  AND p.Activo = 1
  AND p.FechaEliminacion IS NULL
  AND p.IdCompania = @IdCompania
ORDER BY p.Parametro, p.VigenciaDesde;

-- ---------------------------------------------------------------------------
-- 3) Solo filas que la API SÍ incluiría en ObtenerParametrosPorCodigoIncentivoAsync
--    (primer incentivo que matchee; aquí asumimos uno por compañía+código)
-- ---------------------------------------------------------------------------
SELECT
    p.IdIncentivoParametros,
    p.Parametro,
    p.Valor,
    p.Tipo,
    p.TipoParametro,
    p.VigenciaDesde,
    p.VigenciaHasta
FROM [Incentivos].[Incentivo] AS i
INNER JOIN [Incentivos].[IncentivoParametroIncentivo] AS v ON v.IdIncentivo = i.IdIncentivo
INNER JOIN [Incentivos].[IncentivoParametros] AS p ON p.IdIncentivoParametros = v.IdIncentivoParametros
WHERE i.Codigo = @CodigoIncentivo
  AND i.IdCompania = @IdCompania
  AND i.Activo = 1
  AND i.FechaEliminacion IS NULL
  AND p.Activo = 1
  AND p.FechaEliminacion IS NULL
  AND p.IdCompania = @IdCompania
  AND (
        p.Tipo = @TipoPlanesHunter
        OR (
            p.VigenciaDesde <= @FechaVigenciaFin
            AND (p.VigenciaHasta IS NULL OR p.VigenciaHasta >= @FechaVigenciaFin)
        )
      );

-- ---------------------------------------------------------------------------
-- 4) Fuente presupuesto/meta ejecutivo (ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync)
--    Base: vigencia solapada con [@FechaInicioRango, @FechaFinRango]
--    Y (MetaPuntosGerenteNivel1 + tipo PRESUPUESTO o PUNTO) UNION (MetaVentasPorEjecutivo + PRESUPUESTO)
-- ---------------------------------------------------------------------------
SELECT
    p.IdIncentivoParametros,
    p.Parametro,
    p.Valor,
    p.Tipo,
    p.TipoParametro,
    p.VigenciaDesde,
    p.VigenciaHasta,
    N'MetaPuntosGerenteNivel1 + PRESUPUESTO/PUNTO' AS Rama
FROM [Incentivos].[IncentivoParametros] AS p
WHERE p.IdCompania = @IdCompania
  AND p.Activo = 1
  AND p.FechaEliminacion IS NULL
  AND p.Parametro IS NOT NULL
  AND p.VigenciaDesde <= @FechaFinRango
  AND (p.VigenciaHasta IS NULL OR p.VigenciaHasta >= @FechaInicioRango)
  AND UPPER(LTRIM(RTRIM(p.Parametro))) = UPPER(LTRIM(RTRIM(@NombreParametroMeta)))
  AND (
        UPPER(LTRIM(RTRIM(ISNULL(p.Tipo, N'')))) = N'PRESUPUESTO'
        OR UPPER(LTRIM(RTRIM(ISNULL(p.TipoParametro, N'')))) = N'PRESUPUESTO'
        OR UPPER(LTRIM(RTRIM(ISNULL(p.Tipo, N'')))) = N'PUNTO'
        OR UPPER(LTRIM(RTRIM(ISNULL(p.TipoParametro, N'')))) = N'PUNTO'
      )

UNION ALL

SELECT
    p.IdIncentivoParametros,
    p.Parametro,
    p.Valor,
    p.Tipo,
    p.TipoParametro,
    p.VigenciaDesde,
    p.VigenciaHasta,
    N'MetaVentasPorEjecutivo + PRESUPUESTO' AS Rama
FROM [Incentivos].[IncentivoParametros] AS p
WHERE p.IdCompania = @IdCompania
  AND p.Activo = 1
  AND p.FechaEliminacion IS NULL
  AND p.Parametro IS NOT NULL
  AND p.VigenciaDesde <= @FechaFinRango
  AND (p.VigenciaHasta IS NULL OR p.VigenciaHasta >= @FechaInicioRango)
  AND UPPER(LTRIM(RTRIM(p.Parametro))) = UPPER(LTRIM(RTRIM(N'MetaVentasPorEjecutivo')))
  AND (
        UPPER(LTRIM(RTRIM(ISNULL(p.Tipo, N'')))) = N'PRESUPUESTO'
        OR UPPER(LTRIM(RTRIM(ISNULL(p.TipoParametro, N'')))) = N'PRESUPUESTO'
      );

-- ---------------------------------------------------------------------------
-- 5) Cualquier fila con nombre parecido (por si hay typo de mayúsculas/espacios)
-- ---------------------------------------------------------------------------
SELECT
    p.IdIncentivoParametros,
    p.Parametro,
    p.Valor,
    p.Tipo,
    p.TipoParametro,
    p.VigenciaDesde,
    p.VigenciaHasta
FROM [Incentivos].[IncentivoParametros] AS p
WHERE p.IdCompania = @IdCompania
  AND p.Activo = 1
  AND p.FechaEliminacion IS NULL
  AND (
        p.Parametro LIKE N'%MetaPuntos%'
        OR p.Parametro LIKE N'%Gerente%Nivel%'
      )
ORDER BY p.Parametro, p.VigenciaDesde;
