using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Alinea <see cref="FilaTablaIncentivosPorAgenciaDto.VentasPeriodo"/> y <see cref="FilaTablaIncentivosPorAgenciaDto.NumeroEjecutivos"/>
/// con conteos por mes (<see cref="VentasPrimeraCuotaCubPorMesLectura.Cantidad"/> y <see cref="VentasPrimeraCuotaCubPorMesLectura.NumeroEjecutivosDistintos"/>).
/// En flujo internacional la fuente suele ser ventas con <c>IdContratoAffinity</c> sin CUB; en Hunter, conteo por zonificación.
/// </summary>
public static class IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper
{
    /// <summary>
    /// Actualiza filas mensuales cuya <see cref="FilaTablaIncentivosPorAgenciaDto.ReferenciaPrimerDiaMesCalendario"/> coincide con el mes de cada grupo de métricas.
    /// </summary>
    /// <param name="filas">Filas de la tabla (incluida la de totales si existe).</param>
    /// <param name="agrupadasPorMes">Métricas mensuales (precarga Affinity, CUB o Hunter según el flujo).</param>
    public static void SincronizarVentasPeriodoDesdeMetricasMensuales(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes)
    {
        ArgumentNullException.ThrowIfNull(filas);
        if (agrupadasPorMes == null || agrupadasPorMes.Count == 0)
        {
            return;
        }

        var porAnioMes = agrupadasPorMes.ToDictionary(
            g => (g.PrimerDiaMesCalendario.Year, g.PrimerDiaMesCalendario.Month),
            g => (Ventas: (decimal)g.Cantidad, Ejecutivos: g.NumeroEjecutivosDistintos));

        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var clave = (refMes.Year, refMes.Month);
            if (porAnioMes.TryGetValue(clave, out var metricas))
            {
                fila.VentasPeriodo = metricas.Ventas;
                fila.NumeroEjecutivos = metricas.Ejecutivos;
            }

            fila.Cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.FormatearReglaDeTresParaFila(fila);
        }

        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(filas);
    }
}
