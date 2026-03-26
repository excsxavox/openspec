namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Interface para cliente HTTP que consume directamente la API de Affinity
/// </summary>
public interface IAffinityApiCliente
{
    /// <summary>
    /// Obtiene las plantillas HTML del certificado desde Affinity
    /// </summary>
    Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Envía una petición POST a un endpoint de Affinity
    /// </summary>
    /// <param name="endpoint">Ruta del endpoint (ej: /api/sales/person)</param>
    /// <param name="jsonBody">Cuerpo JSON de la petición</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (Exitoso, JsonRespuesta, MensajeError)</returns>
    Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> EnviarPostAsync(
        string endpoint,
        string jsonBody,
        CancellationToken cancellationToken = default);
}








