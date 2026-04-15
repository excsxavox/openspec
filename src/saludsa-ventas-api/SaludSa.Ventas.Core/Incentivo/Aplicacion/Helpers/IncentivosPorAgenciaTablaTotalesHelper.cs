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
        var sumaPuntosNoDigitalizados = filasDatos.Sum(f => f.PuntosNoDigitalizadosPeriodo);
        var sumaVentasDigitalizadas = filasDatos.Sum(f => f.VentasDigitalizadasPeriodo);
        var sumaEjecutivosMensual = filasDatos.Sum(f => f.NumeroEjecutivos);

        var filasConMetaPositiva = filasDatos.Where(f => f.MetaPeriodo > 0m).ToList();
        var metaTotalesEnPuntos = filasConMetaPositiva.Count > 0
            && filasConMetaPositiva.All(f => f.MetaPeriodoEsMetaEnPuntos);
        var sumaRealizado = CalcularNumeradorTotalesReglaDeTres(filasDatos, filasConMetaPositiva);
        var cumplimientoTotales = CumplimientoIncentivosPorAgenciaFormateador.Formatear(sumaRealizado, sumaMeta);

        filas.Add(new FilaTablaIncentivosPorAgenciaDto
        {
            Mes = EtiquetaTotales,
            NumeroEjecutivos = sumaEjecutivosMensual,
            VentasPeriodo = sumaVentas,
            MetaPeriodo = sumaMeta,
            MetaPeriodoEsMetaEnPuntos = metaTotalesEnPuntos,
            PuntosCobradosPeriodo = sumaPuntosCobrados,
            PuntosDigitalizadosPeriodo = sumaPuntosDigitalizados,
            PuntosNoDigitalizadosPeriodo = sumaPuntosNoDigitalizados,
            VentasDigitalizadasPeriodo = sumaVentasDigitalizadas,
            Cumplimiento = cumplimientoTotales,
            EsFilaTotales = true,
            Ventas = null
        });
    }

    /// <summary>
    /// Suma el numerador de la regla de tres para TOTALES: si todas las filas con meta &gt; 0 usan meta en puntos, suma puntos cobrados;
    /// si todas usan meta en ventas, suma ventas del período; si hay mezcla o no hay meta, suma ventas.
    /// </summary>
    private static decimal CalcularNumeradorTotalesReglaDeTres(
        List<FilaTablaIncentivosPorAgenciaDto> filasDatos,
        List<FilaTablaIncentivosPorAgenciaDto> filasConMetaPositiva)
    {
        if (filasConMetaPositiva.Count == 0)
        {
            return filasDatos.Sum(f => f.VentasPeriodo);
        }

        if (filasConMetaPositiva.All(f => f.MetaPeriodoEsMetaEnPuntos))
        {
            return filasDatos.Sum(f => f.PuntosCobradosPeriodo);
        }

        if (filasConMetaPositiva.All(f => !f.MetaPeriodoEsMetaEnPuntos))
        {
            return filasDatos.Sum(f => f.VentasPeriodo);
        }

        return filasDatos.Sum(f => f.VentasPeriodo);
    }
}
