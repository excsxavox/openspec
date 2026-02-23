using Microsoft.Graph;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para integración con Microsoft Entra ID (usuarios internos)
/// </summary>
public class ServicioInternalEntraId : IServicioInternalEntraId
{
    private readonly IConfiguration _configuration;
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly ILoggerPort _loggerEventGrid;
    private GraphServiceClient? _graphClient;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private string? _tenantId;
    private string? _clientId;
    private string? _clientSecret;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de Entra ID interno
    /// </summary>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="servicioKeyVault">Servicio para obtener secretos desde KeyVault</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public ServicioInternalEntraId(
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILoggerPort loggerEventGrid)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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

            var tenantIdSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:TenantId"];
            var clientIdSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:ClientId"];
            var clientSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:ClientSecret"];

            if (string.IsNullOrEmpty(tenantIdSecretName) || string.IsNullOrEmpty(clientIdSecretName) || string.IsNullOrEmpty(clientSecretName))
            {
                throw new InvalidOperationException("Configuración OAuth Interno incompleta: faltan nombres de secretos de KeyVault");
            }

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
                    _loggerEventGrid.Error("Error al obtener configuración de Entra ID interno desde KeyVault", ex);
                    throw new ErrorOperacionException("Error al obtener configuración de Entra ID interno desde KeyVault", ex);
                }
            }

            if (string.IsNullOrEmpty(_tenantId) || string.IsNullOrEmpty(_clientId) || string.IsNullOrEmpty(_clientSecret))
            {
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
                _loggerEventGrid.Error("Error al crear cliente de Microsoft Graph para Entra ID interno", ex);
                return null;
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Verifica si el usuario existe en Entra ID interno por su correo
    /// </summary>
    /// <param name="email">Correo del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si el usuario existe, false en caso contrario</returns>
    public async Task<bool> UsuarioExisteAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var graphClient = await GetGraphClientAsync();
            if (graphClient == null)
            {
                throw new InvalidOperationException("No se puede verificar usuario: Cliente de Graph no disponible (configuración incompleta)");
            }

            var users = await graphClient.Users.GetAsync(config =>
            {
                config.QueryParameters.Filter = $"mail eq '{email}' or userPrincipalName eq '{email}'";
                config.QueryParameters.Top = 1;
            }, cancellationToken);

            return users?.Value?.Count > 0;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al verificar existencia del usuario en Entra ID interno", ex);
            throw new ErrorOperacionException("Error al verificar existencia del usuario en Entra ID interno", ex);
        }
    }
}
