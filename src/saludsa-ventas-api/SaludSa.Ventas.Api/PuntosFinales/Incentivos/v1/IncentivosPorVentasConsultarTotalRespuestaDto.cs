using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Totales agregados de la tabla de incentivos (fila <c>TOTALES</c>): mismos conceptos que la UI (mes, ejecutivos, meta en puntos, ventas del período, cumplimiento).
/// Expuesto por <see cref="IncentivosPorVentasControlador.ConsultarTotal"/> sin listas de detalle; el cálculo no usa CUB (solo ventas Affinity y alcance por zonificación).
/// </summary>
public class IncentivosPorVentasConsultarTotalRespuestaDto
{
    /// <summary>Etiqueta de la fila; normalmente <c>TOTALES</c>.</summary>
    public string Mes { get; set; } = "TOTALES";

    /// <summary>Suma de ejecutivos distintos por mes (misma regla que la fila de totales del caso de uso).</summary>
    public int NumeroEjecutivos { get; set; }

    /// <summary>Meta del período agregada (puntos / unidad de meta según parametrización).</summary>
    public decimal MetaPeriodo { get; set; }

    /// <summary>Total de ventas del período en el universo filtrado.</summary>
    public decimal VentasPeriodo { get; set; }

    /// <summary>Cumplimiento formateado para la UI (p. ej. <c>49.52%</c>).</summary>
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>
    /// Mapea la fila de totales del dominio al contrato de API (solo conteos, sin <c>ventas</c> anidadas).
    /// </summary>
    /// <param name="fila">Fila con <see cref="FilaTablaIncentivosPorAgenciaDto.EsFilaTotales"/> verdadero.</param>
    /// <returns>DTO listo para serializar.</returns>
    public static IncentivosPorVentasConsultarTotalRespuestaDto DesdeFilaTotales(FilaTablaIncentivosPorAgenciaDto fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        return new IncentivosPorVentasConsultarTotalRespuestaDto
        {
            Mes = fila.Mes,
            NumeroEjecutivos = fila.NumeroEjecutivos,
            MetaPeriodo = fila.MetaPeriodo,
            VentasPeriodo = fila.VentasPeriodo,
            Cumplimiento = fila.Cumplimiento
        };
    }
}
