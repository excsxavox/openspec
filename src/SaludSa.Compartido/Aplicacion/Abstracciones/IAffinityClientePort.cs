namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para comunicación HTTP con API de Affinity
/// Implementa arquitectura hexagonal - define el contrato sin depender de implementaciones específicas
/// </summary>
public interface IAffinityClientePort
{
    /// <summary>
    /// Autentica con Affinity API y obtiene token JWT
    /// El token se almacena internamente y se usa automáticamente en peticiones posteriores
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Token de autenticación</returns>
    Task<string> AutenticarAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Realiza una petición GET a un endpoint de Affinity
    /// </summary>
    /// <param name="endpoint">Endpoint relativo (ej: "/catalogues/province")</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>JSON string de la respuesta (campo Data de Affinity si existe, o respuesta completa)</returns>
    Task<string> GetAsync(string endpoint, CancellationToken cancellationToken = default);

    /// <summary>
    /// Realiza una petición POST a un endpoint de Affinity
    /// </summary>
    /// <param name="endpoint">Endpoint relativo (ej: "/sales/person")</param>
    /// <param name="jsonBody">JSON del body a enviar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (éxito, JSON respuesta, mensaje error)</returns>
    Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> PostAsync(
        string endpoint,
        string jsonBody,
        CancellationToken cancellationToken = default);
}
