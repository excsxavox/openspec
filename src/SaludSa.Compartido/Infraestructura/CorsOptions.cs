namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Opciones de configuración para CORS (Cross-Origin Resource Sharing)
/// Configurado en appsettings.json en la sección "Cors"
/// REQUERIDO: Debe configurarse explícitamente con listas de orígenes, métodos y cabeceras permitidos
/// </summary>
public class CorsOptions
{
    public const string SectionName = "Cors";

    /// <summary>
    /// Lista de orígenes permitidos para CORS
    /// REQUERIDO: Debe configurarse explícitamente en appsettings.json
    /// </summary>
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Lista de métodos HTTP permitidos
    /// REQUERIDO: Debe configurarse explícitamente en appsettings.json
    /// </summary>
    public string[] AllowedMethods { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Lista de cabeceras permitidas
    /// REQUERIDO: Debe configurarse explícitamente en appsettings.json
    /// </summary>
    public string[] AllowedHeaders { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Lista de cabeceras expuestas al cliente (opcional)
    /// </summary>
    public string[]? ExposedHeaders { get; set; }
}
