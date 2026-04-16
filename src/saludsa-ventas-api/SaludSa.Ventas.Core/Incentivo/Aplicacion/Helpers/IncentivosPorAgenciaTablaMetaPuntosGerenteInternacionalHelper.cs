using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Flujo internacional (IdAffinity 9): asigna <see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodo"/> en <b>puntos</b>
/// como <c>MetaPuntosGerenteNivel1</c> unitario (por vigencia de presupuesto o respaldo desde parámetros del incentivo) × <see cref="FilaTablaIncentivosPorAgenciaDto.NumeroEjecutivos"/>.
/// Fija <see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodoEsMetaEnPuntos"/> en <c>true</c> para que el cumplimiento sea la regla de tres
/// <c>PuntosCobradosPeriodo / MetaPeriodo × 100</c> (ver <see cref="CumplimientoIncentivosPorAgenciaFormateador"/>).
/// </summary>
public static class IncentivosPorAgenciaTablaMetaPuntosGerenteInternacionalHelper
{
    /// <summary>
    /// Por cada mes, resuelve el valor unitario de <c>MetaPuntosGerenteNivel1</c> y recalcula meta y cumplimiento; vuelve a armar <c>TOTALES</c>.
    /// Si no hay parametrización de puntos nivel 1 (ni respaldo por código de incentivo), no modifica la fila:
    /// conserva la meta previa (p. ej. <c>CMP_NUMERO_METAS</c> del asesor × ejecutivos desde presupuesto).
    /// </summary>
    /// <param name="filas">Filas mensuales (y eventual total previo).</param>
    /// <param name="parametrosPresupuestoMetaPorEjecutivo">
    /// Misma fuente que Hunter: <c>ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync</c> (presupuesto o <c>PUNTO</c> para <c>MetaPuntosGerenteNivel1</c>).
    /// </param>
    /// <param name="parametrosCodigoIncentivoRespaldo">
    /// Opcional; si por mes no hay fila vigente de nivel 1 en <paramref name="parametrosPresupuestoMetaPorEjecutivo"/>,
    /// se usa <see cref="IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto"/> sobre esta lista.
    /// </param>
    public static void AplicarMetaPuntosGerenteNivel1PorMesRecalcularCumplimientoYTotales(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        List<ParametroIncentivoDto> parametrosPresupuestoMetaPorEjecutivo,
        List<ParametroIncentivoDto>? parametrosCodigoIncentivoRespaldo)
    {
        ArgumentNullException.ThrowIfNull(filas);
        ArgumentNullException.ThrowIfNull(parametrosPresupuestoMetaPorEjecutivo);

        var nombreParametroMeta = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1;

        decimal? metaUnitariaRespaldoGlobal = null;
        if (parametrosCodigoIncentivoRespaldo is { Count: > 0 }
            && IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
                parametrosCodigoIncentivoRespaldo,
                nombreParametroMeta,
                out var metaRespaldo))
        {
            metaUnitariaRespaldoGlobal = metaRespaldo;
        }

        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var primerDiaMes = DateOnly.FromDateTime(refMes);
            var ultimoDiaMes = UltimoDiaDelMes(primerDiaMes);
            var sumaUnitaria = SumarValorMetaPuntosGerenteNivel1UnitarioParaMes(
                parametrosPresupuestoMetaPorEjecutivo,
                primerDiaMes,
                ultimoDiaMes);

            if (sumaUnitaria == 0 && metaUnitariaRespaldoGlobal.HasValue)
            {
                sumaUnitaria = metaUnitariaRespaldoGlobal.Value;
            }

            // Sin MetaPuntosGerenteNivel1 vigente: no pisar meta ya calculada (p. ej. CMP_NUMERO_METAS × presupuesto).
            if (sumaUnitaria == 0)
            {
                continue;
            }

            fila.MetaPeriodoEsMetaEnPuntos = true;
            fila.MetaPeriodo = sumaUnitaria * fila.NumeroEjecutivos;
            fila.Cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.FormatearReglaDeTresParaFila(fila);
        }

        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(filas);
    }

    private static DateOnly UltimoDiaDelMes(DateOnly primerDiaMes)
    {
        var ultimo = new DateTime(
                primerDiaMes.Year,
                primerDiaMes.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Unspecified)
            .AddMonths(1)
            .AddDays(-1);
        return DateOnly.FromDateTime(ultimo);
    }

    private static decimal SumarValorMetaPuntosGerenteNivel1UnitarioParaMes(
        List<ParametroIncentivoDto> parametros,
        DateOnly primerDiaMes,
        DateOnly ultimoDiaMes)
    {
        var aplicables = parametros
            .Where(p => AplicaVigenciaAMes(p.VigenciaDesde, p.VigenciaHasta, primerDiaMes, ultimoDiaMes))
            .Where(p => EsParametro(p.Parametro, IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1))
            .ToList();

        return SumarValoresParseados(aplicables);
    }

    private static bool AplicaVigenciaAMes(
        DateOnly vigenciaDesde,
        DateOnly? vigenciaHasta,
        DateOnly primerDiaMes,
        DateOnly ultimoDiaMes) =>
        vigenciaDesde <= ultimoDiaMes && (vigenciaHasta == null || vigenciaHasta >= primerDiaMes);

    private static bool EsParametro(string? parametro, string nombreEsperado)
    {
        if (string.IsNullOrWhiteSpace(parametro))
        {
            return false;
        }

        return string.Equals(parametro.Trim(), nombreEsperado, StringComparison.OrdinalIgnoreCase);
    }

    private static decimal SumarValoresParseados(IEnumerable<ParametroIncentivoDto> filasParametro)
    {
        decimal suma = 0;
        foreach (var p in filasParametro)
        {
            if (IntentarParseDecimal(p.Valor, out var v))
            {
                suma += v;
            }
        }

        return suma;
    }

    private static bool IntentarParseDecimal(string? texto, out decimal valor)
    {
        var t = texto?.Trim() ?? string.Empty;
        if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out valor))
        {
            return true;
        }

        return decimal.TryParse(t, NumberStyles.Number, CultureInfo.GetCultureInfo("es-ES"), out valor);
    }
}
