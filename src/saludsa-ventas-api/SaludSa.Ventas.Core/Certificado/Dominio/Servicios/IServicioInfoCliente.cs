using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para obtener información completa del cliente
/// </summary>
public interface IServicioInfoCliente
{
    /// <summary>
    /// Obtiene información completa del cliente incluyendo datos generales, contactos y direcciones
    /// </summary>
    Task<InfoClienteDominio?> ObtenerInfoAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Entidad de dominio que representa información completa del cliente
/// </summary>
public sealed class InfoClienteDominio
{
    // Datos del interviniente
    public Guid IdInterviniente { get; init; }
    public string? Nombres { get; init; }
    public string? Apellidos { get; init; }
    public string NumeroIdentificacion { get; init; } = string.Empty;
    public string IdCatProvincia { get; init; } = string.Empty;
    public string IdCatCiudad { get; init; } = string.Empty;
    public string CorreoElectronico { get; init; } = string.Empty;

    // Datos del cliente
    public Guid? IdCliente { get; init; }
    public string IdCatGenero { get; init; } = string.Empty;
    public string IdCatEstadoCivil { get; init; } = string.Empty;
    public string IdCatNacionalidad { get; init; } = string.Empty;
    public string IdCatProvinciaNacimiento { get; init; } = string.Empty;
    public DateTime? FechaNacimiento { get; init; }
    public string IdCatProvinciaResidencia { get; init; } = string.Empty;
    public string IdCatCiudadResidencia { get; init; } = string.Empty;
    public string? IdCatProvinciaTrabajo { get; init; }
    public string? IdCatCiudadTrabajo { get; init; }

    // Contactos
    public List<ContactoInfoDominio> Contactos { get; init; } = new();

    // Direcciones
    public DireccionDominio? DireccionDomicilio { get; init; }
    public DireccionDominio? DireccionLaboral { get; init; }
}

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
