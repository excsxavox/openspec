using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Asigna <see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodo"/> en flujo Hunter a partir de filas
/// <c>IncentivoParametros</c> con tipo o <c>TipoParametro</c> presupuesto (insensible a mayúsculas),
/// vigencia que solapa cada mes del rango y <c>Parametro</c> <see cref="IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1"/>
/// (prioritario) o <see cref="IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo"/>.
/// Por mes: suma de <c>Valor</c> parseable × <see cref="FilaTablaIncentivosPorAgenciaDto.NumeroEjecutivos"/>.
/// El cumplimiento en este flujo siempre usa <see cref="FilaTablaIncentivosPorAgenciaDto.VentasPeriodo"/> frente a la meta
/// (<see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodoEsMetaEnPuntos"/> permanece <c>false</c>): no se calculan puntos cobrados en Hunter.
/// </summary>
public static class IncentivosPorAgenciaTablaMetaPresupuestoHunterHelper
{
    /// <summary>
    /// Rellena metas mensuales, recalcula cumplimiento y vuelve a generar la fila <c>TOTALES</c>.
    /// </summary>
    /// <param name="filas">Filas de la tabla (puede incluir fila totales previa).</param>
    /// <param name="parametrosPresupuestoMetaPorEjecutivo">
    /// Parámetros devueltos por <c>IParametrizacionIncentivoRepositorio.ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync</c> con vigencias informadas.
    /// </param>
    public static void AplicarMetaPresupuestoPorMesRecalcularCumplimientoYTotales(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyList<ParametroIncentivoDto> parametrosPresupuestoMetaPorEjecutivo)
    {
        ArgumentNullException.ThrowIfNull(filas);
        ArgumentNullException.ThrowIfNull(parametrosPresupuestoMetaPorEjecutivo);

        if (parametrosPresupuestoMetaPorEjecutivo.Count == 0)
        {
            return;
        }

        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var primerDiaMes = DateOnly.FromDateTime(refMes);
            var ultimoDiaMes = UltimoDiaDelMes(primerDiaMes);
            var sumaUnitaria = SumarValorMetaUnitarioParaMes(
                parametrosPresupuestoMetaPorEjecutivo,
                primerDiaMes,
                ultimoDiaMes);
            fila.MetaPeriodoEsMetaEnPuntos = false;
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

    private static decimal SumarValorMetaUnitarioParaMes(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        DateOnly primerDiaMes,
        DateOnly ultimoDiaMes)
    {
        var aplicables = parametros
            .Where(p => p.VigenciaDesde.HasValue && AplicaVigenciaAMes(p.VigenciaDesde!.Value, p.VigenciaHasta, primerDiaMes, ultimoDiaMes))
            .ToList();

        var nivel1 = aplicables
            .Where(p => EsParametro(p.Parametro, IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1))
            .ToList();
        if (nivel1.Count > 0)
        {
            return SumarValoresParseados(nivel1);
        }

        var porEjecutivo = aplicables
            .Where(p => EsParametro(p.Parametro, IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo))
            .ToList();

        return SumarValoresParseados(porEjecutivo);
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

    private static decimal SumarValoresParseados(IEnumerable<ParametroIncentivoDto> filas)
    {
        decimal suma = 0;
        foreach (var p in filas)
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
