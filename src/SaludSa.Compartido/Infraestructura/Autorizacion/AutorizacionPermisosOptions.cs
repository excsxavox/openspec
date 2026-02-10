namespace SaludSa.Compartido.Infraestructura.Autorizacion;

/// <summary>
/// Opciones de configuración para el middleware de autorización de permisos
/// </summary>
public class AutorizacionPermisosOptions
{
    /// <summary>
    /// Lista de rutas públicas que no requieren validación de permisos
    /// </summary>
    public List<string> RutasPublicas { get; set; } = new();

    /// <summary>
    /// Indica si el middleware está habilitado (útil para feature flags)
    /// </summary>
    public bool Habilitado { get; set; } = true;
}
