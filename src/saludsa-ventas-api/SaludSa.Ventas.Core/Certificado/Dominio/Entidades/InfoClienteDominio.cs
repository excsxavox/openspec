namespace SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa información completa del cliente
/// </summary>
public sealed class InfoClienteDominio
{
    // Datos del interviniente
    public Guid IdInterviniente { get; init; }
    public string? Nombres { get; init; }
    public string? Apellidos { get; init; }

    /// <summary>
    /// Razón social del interviniente (persona jurídica); desde <c>Intervinientes.RazonSocial</c>.
    /// </summary>
    public string? RazonSocial { get; init; }

    public string NumeroIdentificacion { get; init; } = string.Empty;
    public string IdCatProvincia { get; init; } = string.Empty;
    public string IdCatCiudad { get; init; } = string.Empty;
    public string CorreoElectronico { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de fallecimiento del interviniente (tabla <c>Clientes.Intervinientes</c>), si aplica.
    /// </summary>
    public DateTime? FechaFallecimiento { get; init; }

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
