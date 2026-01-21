using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para obtener datos de clientes agrupados por sponsor
/// </summary>
public interface IServicioDatosClientePorSponsor
{
    /// <summary>
    /// Obtiene datos de clientes agrupados por sponsor
    /// </summary>
    Task<IEnumerable<DatosClientePorSponsor>> ObtenerDatosAsync(
        string? numeroIdentificacion,
        Guid? idSponsor,
        CancellationToken cancellationToken = default);
}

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
