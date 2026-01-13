namespace SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para operaciones de venta en Affinity
/// Abstrae la comunicación HTTP con la API de Affinity
/// </summary>
public interface IServicioVentaAffinity
{
    /// <summary>
    /// Registra una persona/venta en Affinity
    /// Endpoint: POST /api/sales/person
    /// </summary>
    /// <param name="jsonBody">Cuerpo JSON serializado con el request de Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (Exitoso, JsonRespuesta, MensajeError)</returns>
    Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> RegistrarPersonaAsync(
        string jsonBody,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra una propiedad/venta en Affinity
    /// Endpoint: POST /api/sales/property
    /// </summary>
    /// <param name="jsonBody">Cuerpo JSON serializado con el request de Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (Exitoso, JsonRespuesta, MensajeError)</returns>
    Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> RegistrarPropiedadAsync(
        string jsonBody,
        CancellationToken cancellationToken = default);
}

