namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

/// <summary>
/// Servicio para cliente HTTP de Affinity
/// Implementa patrón 100% dinámico - sin entidades tipadas
/// Los catálogos se manejan como objetos dinámicos para máxima flexibilidad
/// </summary>
public interface IServicioAffinityCliente
{
    /// <summary>
    /// Autentica con Affinity API y obtiene token JWT
    /// </summary>
    /// <returns>Token de autenticación</returns>
    Task<string> AutenticarAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un catálogo de Affinity de forma completamente dinámica
    /// Retorna JSON string para máxima eficiencia y evitar doble serialización
    /// </summary>
    /// <param name="nombreCatalogo">Nombre del catálogo en configuración</param>
    /// <param name="parametros">Parámetros query string a enviar a Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>JSON array como string (data de la respuesta de Affinity)</returns>
    Task<string> ObtenerCatalogoAsync(
        string nombreCatalogo, 
        Dictionary<string, string>? parametros = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Envía una petición POST a un endpoint de Affinity
    /// </summary>
    /// <param name="endpoint">Endpoint relativo (ej: "sales/person")</param>
    /// <param name="jsonBody">JSON del body a enviar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (éxito, JSON respuesta, mensaje error)</returns>
    Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> EnviarPostAsync(
        string endpoint,
        string jsonBody,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las plantillas HTML de certificado desde Affinity
    /// </summary>
    /// <param name="clientTypeId">ID del tipo de cliente</param>
    /// <param name="planId">ID del plan</param>
    /// <param name="paymentTypeId">ID del tipo de pago</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de plantillas HTML o null si hay error</returns>
    Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default);
}







