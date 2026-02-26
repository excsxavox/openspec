namespace SaludSa.ConexionExterna.Core.Aplicacion.Config;

/// <summary>
/// Opciones de configuración para la URL base del servicio de nombre de archivo de digitalización (Servialamo).
/// Solo se usa en ConexionExterna; la URL viene de Key Vault (KeyVault:ServialamodeBaseUrlSecret).
/// </summary>
public class ServialamodeClienteOptions
{
    /// <summary>
    /// URL base del servicio (ej. getFileName de digitalización).
    /// Debe venir de Key Vault: nombre del secreto en KeyVault:ServialamodeBaseUrlSecret (ej. servialamo-endpoint-dependents).
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;
}
