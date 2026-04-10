namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Respuesta de consulta de agencias en incentivos por puntos: desglose «Ventas realizadas» por vendedor y lugar (flujo internacional con CUB).
/// </summary>
public class IncentivosPorPuntosConsultarAgenciasRespuestaDto
{
    /// <summary>Filas de la tabla por ejecutivo y agencia; vacía en Hunter o sin universo CUB.</summary>
    public List<IncentivosPorPuntosConsultarAgenciasVentasRealizadasFilaDto> VentasRealizadas { get; set; } = new();
}
