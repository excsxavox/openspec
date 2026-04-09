namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Respuesta de <c>POST .../incentivos-por-puntos/consultar-agencias</c>: desglose «Ventas realizadas» por vendedor y lugar (flujo internacional con CUB).
/// </summary>
public class IncentivosPorPuntosConsultarAgenciasRespuestaDto
{
    /// <summary>Filas de la tabla por ejecutivo y agencia; vacía en Hunter o sin universo CUB.</summary>
    public List<IncentivosPorPuntosConsultarAgenciasVentasRealizadasFilaDto> VentasRealizadas { get; set; } = new();
}
