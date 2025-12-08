namespace SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Opciones de configuración para la conexión a Microsoft Fabric
/// </summary>
public class FabricConnectionOptions
{
    /// <summary>
    /// Servidor SQL Analytics Endpoint de Microsoft Fabric
    /// </summary>
    public string Server { get; set; } = string.Empty;

    /// <summary>
    /// Nombre de la base de datos (Lakehouse)
    /// </summary>
    public string Database { get; set; } = string.Empty;

    /// <summary>
    /// Tenant ID de Azure AD
    /// </summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>
    /// Client ID (Application ID) para autenticación Service Principal
    /// </summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// Client Secret para autenticación Service Principal
    /// </summary>
    public string? ClientSecret { get; set; }

    /// <summary>
    /// Timeout de conexión en segundos (default: 30)
    /// </summary>
    public int CommandTimeout { get; set; } = 30;

    /// <summary>
    /// Si es true, usa Managed Identity en lugar de Service Principal
    /// </summary>
    public bool UseManagedIdentity { get; set; } = false;

    /// <summary>
    /// Si es true, habilita el cifrado SSL/TLS (recomendado: true)
    /// </summary>
    public bool Encrypt { get; set; } = true;

    /// <summary>
    /// Si es true, confía en el certificado del servidor sin validarlo (solo para desarrollo)
    /// </summary>
    public bool TrustServerCertificate { get; set; } = false;

    /// <summary>
    /// Construye la cadena de conexión base (sin autenticación)
    /// </summary>
    internal string BuildConnectionString()
    {
        var connectionString = $"Server={Server};Database={Database};";
        
        if (Encrypt)
        {
            connectionString += "Encrypt=True;";
        }
        
        if (TrustServerCertificate)
        {
            connectionString += "TrustServerCertificate=True;";
        }
        
        return connectionString;
    }
}

