namespace SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa un contacto
/// </summary>
public sealed class ContactoInfoDominio
{
    public Guid IdContacto { get; init; }
    public string IdCatTipoContacto { get; init; } = string.Empty;
    public string Telefono { get; init; } = string.Empty;
    public string? Telefono2 { get; init; }
    public string? Telefono3 { get; init; }
}
