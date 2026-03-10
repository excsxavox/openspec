namespace SaludSa.Compartido.Infraestructura.Constantes;

/// <summary>
/// Constantes para endpoints de Affinity API
/// </summary>
public static class AffinityEndpoints
{
    /// <summary>
    /// Endpoint para autenticación en Affinity API. Ruta relativa sin "api/" (BaseUrl ya incluye /api).
    /// </summary>
    public const string Authenticate = "/user/authenticate";
}
