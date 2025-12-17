namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

/// <summary>
/// Puerto para almacenamiento en caché (Redis)
/// </summary>
public interface ICachePort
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
}


