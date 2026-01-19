namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Opciones de configuración para CORS (Cross-Origin Resource Sharing)
/// Configurado en appsettings.json en la sección "Cors"
/// </summary>
public class CorsOptions
{
    public const string SectionName = "Cors";

    /// <summary>
    /// Lista de orígenes permitidos para CORS
    /// Si está vacío o null, se permite cualquier origen (solo para desarrollo)
    /// </summary>
    public string[]? AllowedOrigins { get; set; }

    /// <summary>
    /// Lista de métodos HTTP permitidos
    /// Si está vacío o null, se permiten todos los métodos
    /// </summary>
    public string[]? AllowedMethods { get; set; }

    /// <summary>
    /// Lista de cabeceras permitidas
    /// Si está vacío o null, se permiten todas las cabeceras
    /// </summary>
    public string[]? AllowedHeaders { get; set; }

    /// <summary>
    /// Lista de cabeceras expuestas al cliente
    /// </summary>
    public string[]? ExposedHeaders { get; set; }

    /// <summary>
    /// Indica si se permite cualquier origen (solo para desarrollo)
    /// </summary>
    public bool AllowAnyOrigin { get; set; } = false;

    /// <summary>
    /// Indica si se permite cualquier método HTTP
    /// </summary>
    public bool AllowAnyMethod { get; set; } = false;

    /// <summary>
    /// Indica si se permite cualquier cabecera
    /// </summary>
    public bool AllowAnyHeader { get; set; } = false;
}
