namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

/// <summary>
/// Puerto para cliente HTTP de Affinity
/// Implementa patrón 100% dinámico - sin entidades tipadas
/// Los catálogos se manejan como objetos dinámicos para máxima flexibilidad
/// </summary>
public interface IAffinityClientePort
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
    /// <param name="nombreCatalogo">Nombre del catálogo en configuración (ej: "provincias", "generos")</param>
    /// <param name="id">ID opcional requerido por algunos catálogos (ciudades, planes, zonificacion)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>JSON array como string (data de la respuesta de Affinity)</returns>
    Task<string> ObtenerCatalogoAsync(
        string nombreCatalogo, 
        long? id = null,
        CancellationToken cancellationToken = default);
}


