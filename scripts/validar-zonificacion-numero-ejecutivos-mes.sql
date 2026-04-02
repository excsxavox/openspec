-- ============================================================================
-- Validar N° ejecutivos (COUNT DISTINCT IdUsuario) vs API incentivos por agencia
-- ============================================================================
-- Tabla: [Ventas].[ZonificacionVenta] y [Ventas].[Ventas]
-- Consultas (1)-(3): referencia histórica = ContarUsuariosDistintosConVigenciaEnMesAsync (vigencia en mes en z).
-- El endpoint de incentivos por agencia usa IVentaRepositorio.ContarVendedoresDistintosPorVentasCompletadasConAffinityYCubPrimeraCuotaPorLugaresYMesAsync
-- (IdVendedor distintos en el mismo universo que puntos cobrados: Ventas.FechaVenta en el mes + IdContratoAffinity + EXISTS CUB con ID_CLIENTE_PLAN_PRODUCTO y CMP_FECHA_PAGADA en ese mes).
-- Las secciones (4)-(6) siguen siendo solo ventas sin CUB; para cuadrar con pantalla hay que añadir JOIN a CUB como en la API.
--
-- Ejecutar TODO el script en un solo lote (F5) en la BD donde está el esquema Ventas.
-- Resultados: (1) resumen + total, (2) conteo escalar, (3) detalle zonificación (vigencia en mes; referencia),
--             (4) IdVendedor distintos con venta en el mes + Affinity,
--             (5) conteo IdVendedor distintos (misma lógica que (4), escalar),
--             (6) detalle de ventas del mes (sin ZonificacionVenta).
--
-- Flujo (4–6): solo Ventas — FechaVenta en el mes, Affinity, activo, compañía. La API además filtra
--             IdCatEstado completado (VentaConsultaHelper.IdsCatEstadoCompletado); abajo se replica con IN (...).
--
-- Debes ajustar:
--   @IdCompania
--   INSERT en @Perfiles (o dejar GERENTE/COMISIONA si no usas parámetro en BD)
--
-- Nota: este script NO filtra por IdLugar (toda la compañía). La API sí restringe por
-- lugares del filtro región/zona/agencia; para cuadrar con pantalla hay que volver a
-- añadir EXISTS sobre una lista de IdLugar.
--
-- Mes: por defecto año/mes actuales del servidor (GETDATE). Para un mes fijo,
-- descomenta y usa los SET de @Anio / @Mes al final de la sección de variables.
-- ============================================================================

DECLARE @IdCompania UNIQUEIDENTIFIER = '9D301D44-352B-4A4A-827A-CFC8E02DDFFC'; -- <-- GUID tenant / compañía

-- Mes a evaluar (opción A: calendario del servidor)
DECLARE @Anio INT = YEAR(GETDATE());
DECLARE @Mes INT = MONTH(GETDATE());

-- Opción B: mes fijo (descomenta y comenta la opción A si aplica)
-- DECLARE @Anio INT = 2026;
-- DECLARE @Mes INT = 3;

DECLARE @PrimerDiaMes DATE = DATEFROMPARTS(@Anio, @Mes, 1);
DECLARE @UltimoDiaMes DATE = EOMONTH(@PrimerDiaMes);
DECLARE @FinExclusivo DATETIME2 = DATEADD(DAY, 1, CAST(@UltimoDiaMes AS DATETIME2));

DECLARE @Perfiles TABLE (Codigo NVARCHAR(100) PRIMARY KEY);
INSERT INTO @Perfiles (Codigo) VALUES
    (N'GERENTE'),
    (N'COMISIONA'); -- <-- alinear con IncentivoParametros ZonificacionPerfilesEjecutivos si aplica

-- Una fila con metadatos + conteo (subconsulta; no usar alias z fuera del FROM)
SELECT
    @Anio AS Anio,
    @Mes AS Mes,
    @PrimerDiaMes AS PrimerDiaMes,
    @UltimoDiaMes AS UltimoDiaMes,
    (
        SELECT COUNT(DISTINCT z2.IdUsuario)
        FROM [Ventas].[ZonificacionVenta] AS z2
        WHERE z2.Activo = 1
          AND z2.IdCompania = @IdCompania
          AND z2.IdUsuario <> '00000000-0000-0000-0000-000000000000'
          AND (
                z2.CodigoPerfil IS NULL
                OR LTRIM(RTRIM(z2.CodigoPerfil)) = N''
                OR EXISTS (
                    SELECT 1
                    FROM @Perfiles AS p
                    WHERE UPPER(LTRIM(RTRIM(z2.CodigoPerfil))) = p.Codigo
                )
              )
          AND COALESCE(z2.FechaInicioCambio, z2.FechaCreacion) < @FinExclusivo
          AND (z2.FechaFinCambio IS NULL OR CAST(z2.FechaFinCambio AS DATE) >= @PrimerDiaMes)
    ) AS NumeroEjecutivos;

-- Mismo número, solo el escalar (opcional)
SELECT COUNT(DISTINCT z.IdUsuario) AS NumeroEjecutivos
FROM [Ventas].[ZonificacionVenta] AS z
WHERE z.Activo = 1
  AND z.IdCompania = @IdCompania
  AND z.IdUsuario <> '00000000-0000-0000-0000-000000000000'
  AND (
        z.CodigoPerfil IS NULL
        OR LTRIM(RTRIM(z.CodigoPerfil)) = N''
        OR EXISTS (
            SELECT 1
            FROM @Perfiles AS p
            WHERE UPPER(LTRIM(RTRIM(z.CodigoPerfil))) = p.Codigo
        )
      )
  AND COALESCE(z.FechaInicioCambio, z.FechaCreacion) < @FinExclusivo
  AND (z.FechaFinCambio IS NULL OR CAST(z.FechaFinCambio AS DATE) >= @PrimerDiaMes);

-- ---------------------------------------------------------------------------
-- Detalle: IdUsuario + fechas (y claves) por cada fila que entra en el conteo
-- ---------------------------------------------------------------------------
SELECT
    z.IdZonificacionVenta,
    z.IdUsuario,
    z.IdLugar,
    z.CodigoPerfil,
    z.FechaCreacion,
    z.FechaModificacion,
    z.FechaInicioCambio,
    z.FechaFinCambio,
    COALESCE(z.FechaInicioCambio, z.FechaCreacion) AS InicioVigenciaEvaluada
FROM [Ventas].[ZonificacionVenta] AS z
WHERE z.Activo = 1
  AND z.IdCompania = @IdCompania
  AND z.IdUsuario <> '00000000-0000-0000-0000-000000000000'
  AND (
        z.CodigoPerfil IS NULL
        OR LTRIM(RTRIM(z.CodigoPerfil)) = N''
        OR EXISTS (
            SELECT 1
            FROM @Perfiles AS p
            WHERE UPPER(LTRIM(RTRIM(z.CodigoPerfil))) = p.Codigo
        )
      )
  AND COALESCE(z.FechaInicioCambio, z.FechaCreacion) < @FinExclusivo
  AND (z.FechaFinCambio IS NULL OR CAST(z.FechaFinCambio AS DATE) >= @PrimerDiaMes)
ORDER BY z.IdUsuario, z.FechaCreacion, z.IdZonificacionVenta;

-- ---------------------------------------------------------------------------
-- Alineación API: solo Ventas (IdVendedor distintos; estados completado como VentaConsultaHelper)
-- ---------------------------------------------------------------------------
-- 4) IdVendedor distintos
;WITH VentasDelMes AS (
    SELECT v.IdVendedor
    FROM [Ventas].[Ventas] AS v
    WHERE v.Activo = 1
      AND v.IdCompania = @IdCompania
      AND v.IdContratoAffinity IS NOT NULL
      AND v.IdContratoAffinity > 0
      AND v.FechaVenta IS NOT NULL
      AND v.FechaVenta >= @PrimerDiaMes
      AND v.FechaVenta < @FinExclusivo
      AND v.IdVendedor <> '00000000-0000-0000-0000-000000000000'
      AND v.IdCatEstado IN (N'COMPLETADO', N'87A8C705-9027-427A-8896-7FEF80AC75EB', N'87a8c705-9027-427a-8896-7fef80ac75eb')
)
SELECT DISTINCT vm.IdVendedor
FROM VentasDelMes AS vm
ORDER BY vm.IdVendedor;

-- 5) Mismo universo: conteo escalar
;WITH VentasDelMes AS (
    SELECT v.IdVendedor
    FROM [Ventas].[Ventas] AS v
    WHERE v.Activo = 1
      AND v.IdCompania = @IdCompania
      AND v.IdContratoAffinity IS NOT NULL
      AND v.IdContratoAffinity > 0
      AND v.FechaVenta IS NOT NULL
      AND v.FechaVenta >= @PrimerDiaMes
      AND v.FechaVenta < @FinExclusivo
      AND v.IdVendedor <> '00000000-0000-0000-0000-000000000000'
      AND v.IdCatEstado IN (N'COMPLETADO', N'87A8C705-9027-427A-8896-7FEF80AC75EB', N'87a8c705-9027-427a-8896-7fef80ac75eb')
)
SELECT COUNT(DISTINCT vm.IdVendedor) AS VendedoresDistintosVentasAffinityMes
FROM VentasDelMes AS vm;

-- 6) Detalle ventas del mes (sin ZonificacionVenta)
SELECT
    v.IdVentas,
    v.IdVendedor,
    v.FechaVenta,
    v.IdContratoAffinity,
    v.IdLugar,
    v.IdCatEstado
FROM [Ventas].[Ventas] AS v
WHERE v.Activo = 1
  AND v.IdCompania = @IdCompania
  AND v.IdContratoAffinity IS NOT NULL
  AND v.IdContratoAffinity > 0
  AND v.FechaVenta IS NOT NULL
  AND v.FechaVenta >= @PrimerDiaMes
  AND v.FechaVenta < @FinExclusivo
  AND v.IdVendedor <> '00000000-0000-0000-0000-000000000000'
  AND v.IdCatEstado IN (N'COMPLETADO', N'87A8C705-9027-427A-8896-7FEF80AC75EB', N'87a8c705-9027-427a-8896-7fef80ac75eb')
ORDER BY v.IdVendedor, v.FechaVenta, v.IdVentas;
