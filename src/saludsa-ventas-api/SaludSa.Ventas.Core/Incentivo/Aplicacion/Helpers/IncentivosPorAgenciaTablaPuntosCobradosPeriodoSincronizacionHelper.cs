using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Rellena por mes <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosCobradosPeriodo"/> y
/// <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosDigitalizadosPeriodo"/> a partir del merge ventas + CUB (precarga),
/// con <see cref="VentaRealizadaPuntosCalculadora"/>. Las ventas con certificado se identifican por
/// <c>NumeroCertificado</c> en documentos activos (mismo conjunto que la precarga).
/// </summary>
public static class IncentivosPorAgenciaTablaPuntosCobradosPeriodoSincronizacionHelper
{
    /// <summary>
    /// Por cada mes: suma <c>PuntosCobrados</c> + <c>PuntosCobradosMesesAnteriores</c> de todas las filas del merge (columna cobrados).
    /// Para <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosDigitalizadosPeriodo"/>, aplica la misma suma de cobrados solo a ventas
    /// cuyo <c>IdVentas</c> está en <paramref name="idsVentasConNumeroCertificadoEnDocumentos"/> (join documentación tras CUB).
    /// Recalcula cumplimiento y <c>TOTALES</c>.
    /// </summary>
    /// <param name="filas">Filas de la tabla (mensuales y eventual total previo).</param>
    /// <param name="agrupadasPorMes">Precarga CUB por mes (tras filtro de zona).</param>
    /// <param name="parametrosIncentivoPorAgencia">Parámetros vigentes del incentivo <c>IncentivosPorAgencia</c>.</param>
    /// <param name="idsVentasConNumeroCertificadoEnDocumentos">
    /// <c>IdVentas</c> del universo CUB con documento activo y <c>NumeroCertificado</c> no nulo ni blanco.
    /// </param>
    public static void SincronizarPuntosCobradosPeriodoDesdeVentasCubPorMes(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes,
        IReadOnlyList<ParametroIncentivoDto>? parametrosIncentivoPorAgencia,
        IReadOnlySet<Guid>? idsVentasConNumeroCertificadoEnDocumentos)
    {
        ArgumentNullException.ThrowIfNull(filas);
        if (agrupadasPorMes == null || agrupadasPorMes.Count == 0)
        {
            return;
        }

        var parametros = parametrosIncentivoPorAgencia ?? Array.Empty<ParametroIncentivoDto>();
        var (mapaVentaNueva, mapaUpgrade) = IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros);
        decimal? metaRespaldo = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
                parametros,
                IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
                out var metaLeida)
            ? metaLeida
            : null;

        var idsConNumeroCertificado = idsVentasConNumeroCertificadoEnDocumentos ?? new HashSet<Guid>();
        var sumaPuntosPorAnioMes = new Dictionary<(int Anio, int Mes), decimal>();
        var sumaPuntosDigitalizadosPorAnioMes = new Dictionary<(int Anio, int Mes), decimal>();

        foreach (var grupoMes in agrupadasPorMes)
        {
            if (grupoMes.Filas == null || grupoMes.Filas.Count == 0)
            {
                continue;
            }

            var inicioPeriodo = new DateTime(
                grupoMes.PrimerDiaMesCalendario.Year,
                grupoMes.PrimerDiaMesCalendario.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Unspecified);
            var finExclusivoPeriodo = inicioPeriodo.AddMonths(1);
            var periodo = new PeriodoVentasRealizadas(inicioPeriodo, finExclusivoPeriodo);

            decimal sumaMes = 0;
            decimal sumaDigitalizadosMes = 0;
            foreach (var filaJoin in grupoMes.Filas)
            {
                var venta = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearVentaParaCalculoPuntos(filaJoin);
                var cub = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearLecturaCubDesdeFilaJoin(filaJoin);
                var tieneNumeroCertificado = idsConNumeroCertificado.Contains(filaJoin.IdVentas);
                var detalle = VentaRealizadaPuntosCalculadora.Calcular(
                    venta,
                    periodo,
                    mapaVentaNueva,
                    mapaUpgrade,
                    metaRespaldo,
                    cub,
                    tieneNumeroCertificado);
                var cobradosEnPeriodo = detalle.PuntosCobrados + detalle.PuntosCobradosMesesAnteriores;
                sumaMes += cobradosEnPeriodo;

                if (tieneNumeroCertificado)
                {
                    sumaDigitalizadosMes += cobradosEnPeriodo;
                }
            }

            var clave = (grupoMes.PrimerDiaMesCalendario.Year, grupoMes.PrimerDiaMesCalendario.Month);
            sumaPuntosPorAnioMes[clave] = sumaMes;
            sumaPuntosDigitalizadosPorAnioMes[clave] = sumaDigitalizadosMes;
        }

        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var claveFila = (refMes.Year, refMes.Month);
            if (sumaPuntosPorAnioMes.TryGetValue(claveFila, out var puntos))
            {
                fila.PuntosCobradosPeriodo = puntos;
            }

            if (sumaPuntosDigitalizadosPorAnioMes.TryGetValue(claveFila, out var puntosDigitalizados))
            {
                fila.PuntosDigitalizadosPeriodo = puntosDigitalizados;
            }

            fila.Cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.FormatearReglaDeTresParaFila(fila);
        }

        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(filas);
    }
}
