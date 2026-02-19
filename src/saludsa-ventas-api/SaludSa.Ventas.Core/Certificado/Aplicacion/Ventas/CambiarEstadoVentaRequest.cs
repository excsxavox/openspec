namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

public record CambiarEstadoVentaRequest
{
    public Guid VentaId { get; init; }
    public string NuevoEstado { get; init; } = string.Empty;
    public int UsuarioId { get; init; }
    public string? Observacion { get; init; }
    public long? IdContratoAffinity { get; init; }
}
