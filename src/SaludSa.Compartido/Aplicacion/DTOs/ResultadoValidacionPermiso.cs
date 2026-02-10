namespace SaludSa.Compartido.Aplicacion.DTOs;

/// <summary>
/// Resultado de la validación de un permiso
/// </summary>
public class ResultadoValidacionPermiso
{
    /// <summary>
    /// Indica si el usuario tiene permiso para acceder a la ruta API
    /// </summary>
    public bool Permitido { get; set; }

    /// <summary>
    /// Información del permiso encontrado (si aplica)
    /// </summary>
    public PermisoDto? Permiso { get; set; }

    /// <summary>
    /// Mensaje descriptivo de la validación
    /// </summary>
    public string? Mensaje { get; set; }
}
