using Microsoft.Graph;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para integración con Microsoft Entra ID (usuarios internos)
/// </summary>
public class ServicioInternalEntraId : IServicioInternalEntraId
{
    private readonly IConfiguration _configuration;
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly ILogger<ServicioInternalEntraId> _logger;
    private GraphServiceClient? _graphClient;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private string? _tenantId;
    private string? _clientId;
    private string? _clientSecret;

    public ServicioInternalEntraId(
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILogger<ServicioInternalEntraId> logger)
    {
        _configuration = configuration;
        _servicioKeyVault = servicioKeyVault;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene el cliente de Microsoft Graph configurado para Entra ID interno
    /// </summary>
    private async Task<GraphServiceClient?> GetGraphClientAsync()
    {
        if (_graphClient != null)
            return _graphClient;

        await _semaphore.WaitAsync();
        try
        {
            if (_graphClient != null)
                return _graphClient;

            // Cargar nombres de secretos desde configuración (requeridos)
            var tenantIdSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:TenantId"];
            var clientIdSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:ClientId"];
            var clientSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:ClientSecret"];

            if (string.IsNullOrEmpty(tenantIdSecretName) || string.IsNullOrEmpty(clientIdSecretName) || string.IsNullOrEmpty(clientSecretName))
            {
                _logger.LogError("Configuración OAuth Interno incompleta: faltan nombres de secretos de KeyVault");
                throw new InvalidOperationException("Configuración OAuth Interno incompleta: faltan nombres de secretos de KeyVault");
            }

            // Cargar configuración desde KeyVault
            if (string.IsNullOrEmpty(_tenantId) || string.IsNullOrEmpty(_clientId) || string.IsNullOrEmpty(_clientSecret))
            {
                try
                {
                    _tenantId = await _servicioKeyVault.ObtenerSecretoAsync(tenantIdSecretName);
                    _clientId = await _servicioKeyVault.ObtenerSecretoAsync(clientIdSecretName);
                    _clientSecret = await _servicioKeyVault.ObtenerSecretoAsync(clientSecretName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al obtener configuración de Entra ID interno desde KeyVault");
                    throw new InvalidOperationException("Error al obtener configuración de Entra ID interno desde KeyVault", ex);
                }
            }

            if (string.IsNullOrEmpty(_tenantId) || string.IsNullOrEmpty(_clientId) || string.IsNullOrEmpty(_clientSecret))
            {
                _logger.LogError("Configuración de Entra ID interno incompleta. No se puede crear cliente de Graph.");
                throw new InvalidOperationException("Configuración de Entra ID interno incompleta: faltan valores de secretos");
            }

            try
            {
                var credential = new ClientSecretCredential(
                    _tenantId,
                    _clientId,
                    _clientSecret);

                _graphClient = new GraphServiceClient(credential);
                return _graphClient;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear cliente de Microsoft Graph para Entra ID interno");
                return null;
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<bool> UsuarioExisteAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Verificando existencia del usuario '{Email}' en Entra ID interno", email);
            }

            var graphClient = await GetGraphClientAsync();
            if (graphClient == null)
            {
                _logger.LogWarning("No se puede verificar usuario: Cliente de Graph no disponible (configuración incompleta)");
                throw new InvalidOperationException("No se puede verificar usuario: Cliente de Graph no disponible");
            }

            var users = await graphClient.Users.GetAsync(config =>
            {
                config.QueryParameters.Filter = $"mail eq '{email}' or userPrincipalName eq '{email}'";
                config.QueryParameters.Top = 1;
            }, cancellationToken);

            var existe = users?.Value?.Count > 0;
            
            if (!existe)
            {
                var emailWarning = email;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Usuario '{Email}' no encontrado en Entra ID interno", emailWarning);
                }
            }

            return existe;
        }
        catch (Exception ex)
        {
            var emailError = email;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al verificar existencia del usuario '{Email}' en Entra ID interno", emailError);
            }
            throw;
        }
    }
}

