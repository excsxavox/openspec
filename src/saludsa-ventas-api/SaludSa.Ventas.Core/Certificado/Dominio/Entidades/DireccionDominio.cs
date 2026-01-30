namespace SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa una dirección
/// </summary>
public sealed class DireccionDominio
{
    public string CallePrincipal { get; init; } = string.Empty;
    public string? CalleSecundaria { get; init; }
    public string NumeroCasa { get; init; } = string.Empty;
    public string Sector { get; init; } = string.Empty;
    public string? Referencia { get; init; }
}
