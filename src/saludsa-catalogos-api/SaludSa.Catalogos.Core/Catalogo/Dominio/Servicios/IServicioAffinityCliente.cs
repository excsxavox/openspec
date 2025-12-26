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
}







