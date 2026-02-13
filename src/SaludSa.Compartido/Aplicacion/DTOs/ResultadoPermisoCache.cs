namespace SaludSa.Compartido.Aplicacion.DTOs;

/// <summary>
/// Resultado de permiso almacenado en cache
/// </summary>
public class ResultadoPermisoCache
{
    /// <summary>
    /// Indica si el usuario tiene permiso
    /// </summary>
    public bool Permitido { get; set; }

    /// <summary>
    /// Información del permiso (si aplica)
    /// </summary>
    public PermisoDto? Permiso { get; set; }

    /// <summary>
    /// Mensaje descriptivo
    /// </summary>
    public string? Mensaje { get; set; }

    /// <summary>
    /// Timestamp de cuando se cacheó el resultado
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Fecha de expiración del cache
    /// </summary>
    public DateTime ExpiraEn { get; set; }
}
