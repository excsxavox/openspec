namespace SaludSa.Compartido.Infraestructura.Clientes;

/// <summary>
/// Opciones de configuración para el cliente de CustomerSupport API.
/// La URL base debe venir de Azure Key Vault (no almacenar en appsettings.json).
/// </summary>
public class CustomerSupportClienteOptions
{
    /// <summary>
    /// URL base de CustomerSupport API.
    /// Debe venir de Key Vault: CustomerSupport--BaseUrl
    /// Ejemplo: https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;
}
