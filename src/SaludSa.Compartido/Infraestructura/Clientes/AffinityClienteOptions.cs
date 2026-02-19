namespace SaludSa.Compartido.Infraestructura.Clientes;

/// <summary>
/// Opciones de configuración para el cliente de Affinity API
/// Las credenciales deben venir de Azure Key Vault (no almacenar en appsettings.json)
/// </summary>
public class AffinityClienteOptions
{
    /// <summary>
    /// Usuario para autenticación en Affinity API
    /// Debe venir de Key Vault: Affinity--Username
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Password para autenticación en Affinity API
    /// Debe venir de Key Vault: Affinity--Password
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// URL base de Affinity API
    /// Debe venir de Key Vault: Affinity--BaseUrl
    /// Ejemplo: https://api.affinity.com
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;
}
