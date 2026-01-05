using System.Net.Http.Json;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.NotifyExportJobFunction.Domain.Entities;
using SaludSa.NotifyExportJobFunction.Domain.Ports;

namespace SaludSa.NotifyExportJobFunction.Infrastructure.Adapter;

/// <summary>
/// Adaptador HTTP para comunicarse con el Realtime Gateway.
/// Obtiene la URL base directamente desde Azure Key Vault.
/// </summary>
public class RealtimeGatewayAdapter : IRealtimeGatewayPort
{
    private readonly HttpClient _httpClient;
    private readonly string _realtimeGatewayUrl;
    private readonly ILogger<RealtimeGatewayAdapter> _logger;

    /// <summary>
    /// Crea una instancia del adaptador usando Key Vault para obtener la URL base.
    /// </summary>
    /// <param name="httpClient">Cliente HTTP para realizar las peticiones</param>
    /// <param name="configuration">Configuración que contiene las opciones de Key Vault</param>
    /// <param name="secretName">Nombre del secret que contiene la URL base del Realtime Gateway</param>
    /// <param name="logger">Logger opcional</param>
    public RealtimeGatewayAdapter(
        HttpClient httpClient,
        IConfiguration configuration,
        string secretName,
        ILogger<RealtimeGatewayAdapter> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var keyVaultUri = configuration["KeyVault:VaultUri"] 
            ?? throw new InvalidOperationException("KeyVault:VaultUri no está configurado");

        if (string.IsNullOrEmpty(secretName))
        {
            throw new ArgumentNullException(nameof(secretName),
                "Nombre del secret es requerido. Configure 'KeyVault:RealtimeGatewaySecretName'");
        }

        try
        {
            // Crear credencial según el entorno (igual que ServicioKeyVault)
            var credencial = CrearCredencial(configuration);

            // Conectar a Key Vault
            var secretClient = new SecretClient(
                new Uri(keyVaultUri),
                credencial);

            // Obtener el secret de la URL base
            KeyVaultSecret secret = secretClient.GetSecret(secretName);
            _realtimeGatewayUrl = secret.Value;

            if (string.IsNullOrEmpty(_realtimeGatewayUrl))
            {
                throw new InvalidOperationException(
                    $"El secret '{secretName}' en Key Vault está vacío");
            }

            _logger.LogInformation("[RealtimeGateway] URL obtenida desde Key Vault secret: {SecretName}", secretName);
        }
        catch (Exception ex) when (ex is not ArgumentNullException && ex is not InvalidOperationException)
        {
            _logger.LogError(ex, "[RealtimeGateway] Error al obtener secret desde Key Vault");
            throw new InvalidOperationException(
                $"No se pudo obtener el secret '{secretName}' desde Key Vault: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Crea la credencial apropiada según la configuración y el entorno.
    /// - Local: Usa credenciales de aplicación de Entra ID (ClientId, ClientSecret, TenantId) si están configuradas
    /// - Azure: Usa Managed Identity cuando UsarManagedIdentity es true
    /// - Fallback: DefaultAzureCredential (Azure CLI, Visual Studio, etc.)
    /// </summary>
    private Azure.Core.TokenCredential CrearCredencial(IConfiguration configuration)
    {
        // Detectar si estamos en Azure
        var estaEnAzure = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")) ||
                          !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MSI_ENDPOINT")) ||
                          !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IDENTITY_ENDPOINT"));

        var usarManagedIdentityValue = configuration["KeyVault:UsarManagedIdentity"];
        var usarManagedIdentity = !string.IsNullOrEmpty(usarManagedIdentityValue) && 
                                  bool.TryParse(usarManagedIdentityValue, out var parsed) && parsed;       // Si estamos en Azure y UsarManagedIdentity es true, usar Managed Identity
        if (estaEnAzure && usarManagedIdentity)
        {
            _logger.LogInformation("Entorno Azure detectado. Usando Managed Identity para autenticación con Key Vault");
            return new ManagedIdentityCredential();
        }

        // En desarrollo local: usar credenciales de aplicación de Entra ID si están configuradas
        var tenantId = configuration["KeyVault:TenantId"];
        var clientId = configuration["KeyVault:ClientId"];
        var clientSecret = configuration["KeyVault:ClientSecret"];

        if (!string.IsNullOrWhiteSpace(clientId) && 
            !string.IsNullOrWhiteSpace(clientSecret) && 
            !string.IsNullOrWhiteSpace(tenantId))
        {
            _logger.LogInformation("Usando autenticación con credenciales de aplicación de Entra ID (Client Secret)");
            return new ClientSecretCredential(tenantId, clientId, clientSecret);
        }

        // Si NO estamos en Azure, usar DefaultAzureCredential (intenta Azure CLI, Visual Studio, etc.)
        _logger.LogInformation("Usando DefaultAzureCredential para autenticación con Key Vault (intentará Azure CLI, Visual Studio, etc.)");
        return new DefaultAzureCredential(new DefaultAzureCredentialOptions
        {
            ExcludeInteractiveBrowserCredential = true
        });
    }

    public async Task NotificarAsync(ExportJobEvent evento, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"{_realtimeGatewayUrl.TrimEnd('/')}/internal/realtime/exports/notify";

            var response = await _httpClient.PostAsJsonAsync(url, evento, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException(
                    $"Error al notificar al Realtime Gateway. Status: {response.StatusCode}, Response: {errorContent}");
            }

            _logger.LogDebug("Notificación enviada al Realtime Gateway: JobId={JobId}", evento.JobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación al Realtime Gateway: JobId={JobId}", evento.JobId);
            throw;
        }
    }
}