namespace SaludSa.Ventas.Infraestructura.Servicios.Datos;

/// <summary>
/// Datos del cliente para construir el request
/// </summary>
internal sealed class DatosCliente
{
    public string? Nombres { get; set; }
    public string? Apellidos { get; set; }
    public string? NombresCompletos { get; set; }
    public string? NumeroIdentificacion { get; set; }
    public string? TipoIdentificacion { get; set; }
    public string? TipoIdentificacion2 { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? Genero { get; set; }
    public string? Provincia { get; set; }
}
