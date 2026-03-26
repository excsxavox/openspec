using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;

/// <summary>
/// Último eslabón habitual: agrega la fila <c>TOTALES</c> sumando las filas que no son de totales.
/// </summary>
public class ManejadorAgregarFilaTotalesIncentivosPorAgencia : IIncentivosPorAgenciaTablaManejador
{
    private const int OrdenEjecucion = 100;
    private const string EtiquetaTotales = "TOTALES";

    /// <inheritdoc />
    public int Orden => OrdenEjecucion;

    /// <inheritdoc />
    public Task ManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        cancellationToken.ThrowIfCancellationRequested();

        var filasDatos = contexto.Filas.Where(f => !f.EsFilaTotales).ToList();
        if (filasDatos.Count == 0)
        {
            return Task.CompletedTask;
        }

        contexto.Filas.RemoveAll(f => f.EsFilaTotales);

        var sumaMeta = filasDatos.Sum(f => f.MetaPeriodo);
        var sumaVentas = filasDatos.Sum(f => f.VentasPeriodo);
        var sumaPuntosCobrados = filasDatos.Sum(f => f.PuntosCobradosPeriodo);
        var sumaPuntosDigitalizados = filasDatos.Sum(f => f.PuntosDigitalizadosPeriodo);

        var cumplimientoTotales = sumaMeta > 0
            ? FormatearPorcentaje(sumaVentas / sumaMeta * 100)
            : "0,00%";

        contexto.Filas.Add(new FilaTablaIncentivosPorAgenciaDto
        {
            Mes = EtiquetaTotales,
            NumeroEjecutivos = 0,
            MetaPeriodo = sumaMeta,
            VentasPeriodo = sumaVentas,
            PuntosCobradosPeriodo = sumaPuntosCobrados,
            PuntosDigitalizadosPeriodo = sumaPuntosDigitalizados,
            Cumplimiento = cumplimientoTotales,
            EsFilaTotales = true
        });

        return Task.CompletedTask;
    }

    private static string FormatearPorcentaje(decimal valor)
    {
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        return $"{valor.ToString("F2", cultura)}%";
    }
}
