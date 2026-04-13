namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Agrupación por mes calendario de ventas con primera cuota CUB para la respuesta de consulta por agencia.
/// </summary>
public class VentasPrimeraCuotaCubMesRespuestaDto
{
    /// <summary>Primer día del mes de agrupación.</summary>
    public DateTime PrimerDiaMesCalendario { get; set; }

    /// <summary>Número de filas en <see cref="Filas"/>.</summary>
    public int Cantidad { get; set; }

    /// <summary>Ventas + CUB del mes.</summary>
    public List<VentaConPrimeraCuotaCubPeriodoFilaRespuestaDto> Filas { get; set; } = new();
}
