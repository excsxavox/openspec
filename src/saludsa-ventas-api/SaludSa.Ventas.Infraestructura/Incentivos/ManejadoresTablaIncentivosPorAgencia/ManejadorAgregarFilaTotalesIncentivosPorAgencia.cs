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

        var sumaVentas = filasDatos.Sum(f => f.VentasPeriodo);
        var sumaMeta = filasDatos.Sum(f => f.MetaPeriodo);
        var sumaPuntosCobrados = filasDatos.Sum(f => f.PuntosCobradosPeriodo);
        var sumaPuntosDigitalizados = filasDatos.Sum(f => f.PuntosDigitalizadosPeriodo);
        var sumaEjecutivosMensual = filasDatos.Sum(f => f.NumeroEjecutivos);

        var cumplimientoTotales = CumplimientoIncentivosPorAgenciaFormateador.Formatear(sumaVentas, sumaMeta);

        contexto.Filas.Add(new FilaTablaIncentivosPorAgenciaDto
        {
            Mes = EtiquetaTotales,
            NumeroEjecutivos = sumaEjecutivosMensual,
            VentasPeriodo = sumaVentas,
            MetaPeriodo = sumaMeta,
            PuntosCobradosPeriodo = sumaPuntosCobrados,
            PuntosDigitalizadosPeriodo = sumaPuntosDigitalizados,
            Cumplimiento = cumplimientoTotales,
            EsFilaTotales = true,
            Ventas = null
        });

        return Task.CompletedTask;
    }
}
