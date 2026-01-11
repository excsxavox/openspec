namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con los datos de la venta
/// </summary>
public record CambiarEstadoVentaResponse
{
    public Guid VentaId { get; init; }
    public string EstadoActual { get; init; } = string.Empty;
    public DateTime FechaCambio { get; init; }
    public string EstadoAnterior { get; init; } = string.Empty;
}
