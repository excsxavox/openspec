namespace SaludSa.Ventas.Infraestructura.Constantes;

/// <summary>
/// Constantes para endpoints y valores de Affinity API
/// </summary>
public static class AffinityConstantes
{
    /// <summary>
    /// Endpoint para autenticación en Affinity API
    /// Usa el mismo endpoint que Catalogos: /user/authenticate
    /// </summary>
    public const string AuthenticateEndpoint = "/user/authenticate";
    
    /// <summary>
    /// Clave de configuración para el username de Affinity
    /// </summary>
    public const string ConfigKeyUsername = "Affinity:Username";
    
    /// <summary>
    /// Marcador para reemplazo de directorio en URLs de imágenes
    /// </summary>
    public const string MarcadorDirectorio = "[@directorio]";
}
