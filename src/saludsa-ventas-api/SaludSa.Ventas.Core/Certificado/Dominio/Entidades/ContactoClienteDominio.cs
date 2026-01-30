namespace SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa un contacto del cliente
/// </summary>
public sealed class ContactoClienteDominio
{
    public string TipoContacto { get; init; } = string.Empty; // Código del catálogo
    public string Telefono { get; init; } = string.Empty;
    public string? Telefono2 { get; init; }
    public string? Telefono3 { get; init; }
}
