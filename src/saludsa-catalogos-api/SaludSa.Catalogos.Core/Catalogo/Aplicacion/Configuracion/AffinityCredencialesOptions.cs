namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

/// <summary>
/// Opciones de configuración para credenciales de Affinity API
/// ESTAS CREDENCIALES DEBEN VENIR DEL AZURE KEY VAULT
/// NO almacenar en appsettings.json
/// </summary>
public class AffinityCredencialesOptions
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
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;
}

