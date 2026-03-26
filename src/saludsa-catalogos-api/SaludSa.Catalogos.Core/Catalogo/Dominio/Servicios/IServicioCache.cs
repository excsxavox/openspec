namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

/// <summary>
/// Servicio para almacenamiento en caché (Redis)
/// </summary>
public interface IServicioCache
{
    Task<T?> ObtenerAsync<T>(string clave, CancellationToken cancellationToken = default);
    Task GuardarAsync<T>(string clave, T valor, TimeSpan? expiracion = null, CancellationToken cancellationToken = default);
    Task<bool> ExisteAsync(string clave, CancellationToken cancellationToken = default);
    Task EliminarAsync(string clave, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Intenta obtener un lock distribuido (solo si la clave NO existe)
    /// </summary>
    /// <param name="clave">Clave del lock</param>
    /// <param name="valor">Valor único para identificar quién tiene el lock</param>
    /// <param name="expiracion">Tiempo de expiración del lock</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si obtuvo el lock, False si ya existe</returns>
    Task<bool> IntentarObtenerLockAsync(string clave, string valor, TimeSpan expiracion, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Libera un lock distribuido (solo si el valor coincide)
    /// </summary>
    /// <param name="clave">Clave del lock</param>
    /// <param name="valor">Valor que se usó al obtener el lock</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task LiberarLockAsync(string clave, string valor, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene el valor raw (sin deserializar) desde el cache
    /// Útil para operaciones donde se necesita el JSON string directamente
    /// </summary>
    /// <param name="clave">Clave del valor</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>JSON string sin procesar, o null si no existe</returns>
    Task<string?> ObtenerRawAsync(string clave, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Limpia todas las claves de Redis que coincidan con el patrón especificado
    /// </summary>
    /// <param name="patron">Patrón de claves a eliminar (ej: "affinity:catalogos:*" o "*" para todas). Usa * como comodín</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Número de claves eliminadas</returns>
    Task<long> LimpiarPorPatronAsync(string patron, CancellationToken cancellationToken = default);
}


