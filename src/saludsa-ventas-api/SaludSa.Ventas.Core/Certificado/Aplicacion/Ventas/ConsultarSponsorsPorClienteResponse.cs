namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con la lista de sponsors asociados a un cliente.
/// </summary>
public record ConsultarSponsorsPorClienteResponse
{
    /// <summary>
    /// Lista de sponsors (compañías) en los que el cliente tiene relación (interviniente o ventas).
    /// </summary>
    public List<SponsorSimpleDto> Sponsors { get; init; } = new();
}
