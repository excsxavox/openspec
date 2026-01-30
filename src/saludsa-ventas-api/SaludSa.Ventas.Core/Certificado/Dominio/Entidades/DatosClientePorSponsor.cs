namespace SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa datos de cliente agrupados por sponsor
/// </summary>
public sealed class DatosClientePorSponsor
{
    public Guid IdSponsor { get; init; }
    public string NombreSponsor { get; init; } = string.Empty;
    public string NumeroIdentificacion { get; init; } = string.Empty;
    public string Ubicacion { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public List<ContactoClienteDominio> Contactos { get; init; } = new();
}
