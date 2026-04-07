using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Recalcula la fila <c>TOTALES</c> de la tabla de incentivos por agencia a partir de las filas mensuales.
/// </summary>
public static class IncentivosPorAgenciaTablaTotalesHelper
{
    private const string EtiquetaTotales = "TOTALES";

    /// <summary>
    /// Elimina cualquier fila existente con <see cref="FilaTablaIncentivosPorAgenciaDto.EsFilaTotales"/> y agrega una nueva sumando las filas de datos.
    /// </summary>
    /// <param name="filas">Lista mutable de filas de la tabla.</param>
    public static void AgregarOReemplazarFilaTotales(List<FilaTablaIncentivosPorAgenciaDto> filas)
    {
        ArgumentNullException.ThrowIfNull(filas);

        var filasDatos = filas.Where(f => !f.EsFilaTotales).ToList();
        if (filasDatos.Count == 0)
        {
            return;
        }

        filas.RemoveAll(f => f.EsFilaTotales);

        var sumaVentas = filasDatos.Sum(f => f.VentasPeriodo);
        var sumaMeta = filasDatos.Sum(f => f.MetaPeriodo);
        var sumaPuntosCobrados = filasDatos.Sum(f => f.PuntosCobradosPeriodo);
        var sumaPuntosDigitalizados = filasDatos.Sum(f => f.PuntosDigitalizadosPeriodo);
        var sumaVentasDigitalizadas = filasDatos.Sum(f => f.VentasDigitalizadasPeriodo);
        var sumaEjecutivosMensual = filasDatos.Sum(f => f.NumeroEjecutivos);

        var cumplimientoTotales = CumplimientoIncentivosPorAgenciaFormateador.Formatear(sumaVentas, sumaMeta);

        filas.Add(new FilaTablaIncentivosPorAgenciaDto
        {
            Mes = EtiquetaTotales,
            NumeroEjecutivos = sumaEjecutivosMensual,
            VentasPeriodo = sumaVentas,
            MetaPeriodo = sumaMeta,
            PuntosCobradosPeriodo = sumaPuntosCobrados,
            PuntosDigitalizadosPeriodo = sumaPuntosDigitalizados,
            VentasDigitalizadasPeriodo = sumaVentasDigitalizadas,
            Cumplimiento = cumplimientoTotales,
            EsFilaTotales = true,
            Ventas = null
        });
    }
}
