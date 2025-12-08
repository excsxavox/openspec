namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Opciones de configuración para Azure Key Vault
/// </summary>
public class OpcionesKeyVault
{
    /// <summary>
    /// Sección de configuración en appsettings.json
    /// </summary>
    public const string Seccion = "AzureKeyVault";

    /// <summary>
    /// URL del Key Vault (ej: https://mi-keyvault.vault.azure.net/)
    /// </summary>
    public string UrlKeyVault { get; set; } = string.Empty;

    /// <summary>
    /// Indica si se debe usar Managed Identity de Azure para autenticación.
    /// Si es false, se usará DefaultAzureCredential que soporta múltiples métodos.
    /// </summary>
    public bool UsarManagedIdentity { get; set; } = true;

    /// <summary>
    /// ID del tenant de Azure AD (opcional, para desarrollo local)
    /// </summary>
    public string? TenantId { get; set; }

    /// <summary>
    /// ID de la aplicación/cliente de Azure AD (opcional, para desarrollo local)
    /// </summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// Secreto de la aplicación de Azure AD (opcional, para desarrollo local)
    /// </summary>
    public string? ClientSecret { get; set; }

    /// <summary>
    /// Tiempo de caché en segundos para los secretos (0 = sin caché)
    /// </summary>
    public int TiempoCacheSegundos { get; set; } = 300;

    /// <summary>
    /// Indica si está habilitado el servicio de Key Vault
    /// </summary>
    public bool Habilitado { get; set; } = true;
}

