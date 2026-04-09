namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Respuesta de <c>POST .../incentivos-por-puntos/consultar-normal</c>: mismas reglas y consultas que <c>consultar-total</c>, con DTO reducido a las columnas de la vista normal.
/// </summary>
public class IncentivosPorPuntosConsultarNormalRespuestaDto
{
    /// <summary>Filas por mes y fila <c>TOTALES</c> cuando el caso de uso la incluye.</summary>
    public List<IncentivosPorPuntosConsultarNormalFilaDto> Filas { get; set; } = new();
}
