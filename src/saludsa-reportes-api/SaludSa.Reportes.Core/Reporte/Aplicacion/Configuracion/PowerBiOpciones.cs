namespace Reportes.Aplicacion.Configuracion;

/// <summary>
/// Opciones de configuración para la integración con Power BI.
/// Se configura en la sección "PowerBi" de appsettings.json.
/// </summary>
public class PowerBiOpciones
{
    /// <summary>Nombre de la sección en appsettings.json.</summary>
    public const string SeccionNombre = "PowerBi";

    /// <summary>
    /// URL base de la API de Power BI REST.
    /// Valor por defecto configurado en appsettings.json: https://api.powerbi.com/
    /// </summary>
    public string ApiUrl { get; set; } = string.Empty;

    /// <summary>
    /// Scope de autenticación para Power BI.
    /// Valor por defecto configurado en appsettings.json: https://analysis.windows.net/powerbi/api/.default
    /// </summary>
    public string Scope { get; set; } = string.Empty;

    /// <summary>Tenant ID de Azure AD. Se resuelve desde Key Vault (PowerBi--TenantId).</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Client ID del Service Principal. Se resuelve desde Key Vault (PowerBi--ClientId).</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Client Secret del Service Principal. Se resuelve desde Key Vault (PowerBi--ClientSecret).</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>ID del workspace de Power BI. Se resuelve desde Key Vault (PowerBi--WorkspaceId).</summary>
    public string WorkspaceId { get; set; } = string.Empty;

    /// <summary>
    /// Diccionario de reportes disponibles: clave → Report ID (GUID).
    /// Ejemplo: { "adm_indicadores": "guid-aqui" }
    /// </summary>
    public Dictionary<string, string> Reportes { get; set; } = new();
}
