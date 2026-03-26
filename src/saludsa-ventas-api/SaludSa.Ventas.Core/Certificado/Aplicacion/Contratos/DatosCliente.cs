namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Datos del cliente para construir el request
/// </summary>
public sealed class DatosCliente
{
    public string? Nombres { get; set; }
    public string? Apellidos { get; set; }
    public string? NombresCompletos { get; set; }
    public string? NumeroIdentificacion { get; set; }
    public string? TipoIdentificacion { get; set; }
    public string? TipoIdentificacion2 { get; set; }
    public DateTime? FechaNacimiento { get; set; }

    /// <summary>
    /// Descripción del género del cliente (resuelto desde IdCatGenero vía catálogo GENEROS)
    /// </summary>
    public string? Genero { get; set; }

    /// <summary>
    /// Nombre de la provincia del interviniente (resuelto desde IdCatProvincia vía catálogo PROVINCIAS)
    /// </summary>
    public string? Provincia { get; set; }

    /// <summary>
    /// Razón social del interviniente (para persona jurídica). Se usa como fallback cuando Nombres/Apellidos están vacíos.
    /// </summary>
    public string? RazonSocial { get; set; }

    /// <summary>
    /// Giro de negocio del interviniente (para empresas). Procede de la tabla Interviniente.
    /// </summary>
    public string? GiroNegocio { get; set; }
}
