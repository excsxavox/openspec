namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Respuesta de <c>POST .../incentivos-por-puntos/consultar-total</c>: cantidad de filas del reporte con los mismos filtros que <see cref="IncentivosPorPuntosControlador.Consultar"/>, sin devolver el detalle.
/// </summary>
public class IncentivosPorPuntosConsultarTotalRespuestaDto
{
    /// <summary>
    /// Número de registros que devolvería la consulta completa (sin paginar en el caso de uso).
    /// </summary>
    public int TotalRegistros { get; set; }
}
