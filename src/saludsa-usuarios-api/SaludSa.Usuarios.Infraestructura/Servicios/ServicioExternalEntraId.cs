using Microsoft.Graph;
using Microsoft.Graph.Models;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para integración con Microsoft Entra External ID (Azure AD B2C)
/// </summary>
public class ServicioExternalEntraId : IServicioExternalEntraId
{
    private readonly IConfiguration _configuration;
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly ILogger<ServicioExternalEntraId> _logger;
    private GraphServiceClient? _graphClient;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private string? _tenantId;
    private string? _clientId;
    private string? _clientSecret;

    public ServicioExternalEntraId(
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILogger<ServicioExternalEntraId> logger)
    {
        _configuration = configuration;
        _servicioKeyVault = servicioKeyVault;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene el cliente de Microsoft Graph configurado para External Entra ID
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
            var tenantIdSecretName = _configuration["OAuth:Externo:KeyVaultSecrets:TenantId"];
            var clientIdSecretName = _configuration["OAuth:Externo:KeyVaultSecrets:ClientId"];
            var clientSecretName = _configuration["OAuth:Externo:KeyVaultSecrets:ClientSecret"];

            if (string.IsNullOrEmpty(tenantIdSecretName) || string.IsNullOrEmpty(clientIdSecretName) || string.IsNullOrEmpty(clientSecretName))
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Configuración OAuth Externo incompleta: faltan nombres de secretos de KeyVault");
                }
                throw new InvalidOperationException("Configuración OAuth Externo incompleta: faltan nombres de secretos de KeyVault");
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
                    if (_logger.IsEnabled(LogLevel.Error))
                    {
                        _logger.LogError(ex, "Error al obtener configuración de External Entra ID desde KeyVault");
                    }
                    throw new InvalidOperationException("Error al obtener configuración de External Entra ID desde KeyVault", ex);
                }
            }

            if (string.IsNullOrEmpty(_tenantId) || string.IsNullOrEmpty(_clientId) || string.IsNullOrEmpty(_clientSecret))
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Configuración de External Entra ID incompleta. No se puede crear cliente de Graph.");
                }
                throw new InvalidOperationException("Configuración de External Entra ID incompleta: faltan valores de secretos");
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
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError(ex, "Error al crear cliente de Microsoft Graph");
                }
                return null;
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<string?> CrearInvitacionAsync(
        string email,
        string nombreCompleto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Creando invitación en Entra External ID para usuario: {Email}", email);
            }

            var graphClient = await GetGraphClientAsync();
            if (graphClient == null)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("No se puede crear invitación: Cliente de Graph no disponible (configuración incompleta)");
                }
                return null;
            }

            // Usar la URL de redirección de invitación (requerida)
            var redirectUrl = _configuration["OAuth:Externo:InvitationRedirectUrl"];
            if (string.IsNullOrEmpty(redirectUrl))
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Configuración OAuth Externo incompleta: falta InvitationRedirectUrl");
                }
                throw new InvalidOperationException("Configuración OAuth Externo incompleta: falta InvitationRedirectUrl");
            }

            var invitation = new Invitation
            {
                InvitedUserEmailAddress = email,
                InvitedUserDisplayName = nombreCompleto,
                SendInvitationMessage = false, // Microsoft envía el email automáticamente
                InviteRedirectUrl = redirectUrl,
                InvitedUserMessageInfo = new InvitedUserMessageInfo
                {
                    CustomizedMessageBody = $"Hola {ObtenerPrimerNombre(nombreCompleto)}, has sido invitado a unirse a la plataforma SaludSa. Haz clic en el enlace para aceptar la invitación y configurar tu cuenta."
                }
            };

            var createdInvitation = await graphClient.Invitations.PostAsync(invitation, cancellationToken: cancellationToken);

            if (createdInvitation?.InvitedUser != null && !string.IsNullOrEmpty(createdInvitation.InvitedUser.Id))
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var userId = createdInvitation.InvitedUser.Id;
                    _logger.LogInformation(
                        "Invitación creada exitosamente en Entra External ID para '{Email}'. Usuario ID: {UserId}",
                        email,
                        userId);
                }
                return createdInvitation.InvitedUser.Id;
            }

            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("La invitación se creó pero no se obtuvo el ID del usuario para '{Email}'", email);
            }
            return null;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear invitación en Entra External ID para usuario '{Email}'", email);
            }
            // No lanzar excepción para no afectar la creación local del usuario
            return null;
        }
    }

    public async Task<bool> UsuarioExisteAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var graphClient = await GetGraphClientAsync();
            if (graphClient == null)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("No se puede verificar usuario: Cliente de Graph no disponible (configuración incompleta)");
                }
                return false;
            }

            var users = await graphClient.Users.GetAsync(config =>
            {
                config.QueryParameters.Filter = $"mail eq '{email}' or userPrincipalName eq '{email}'";
                config.QueryParameters.Top = 1;
            }, cancellationToken);

            return users?.Value?.Count > 0;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al verificar existencia del usuario '{Email}' en Entra External ID", email);
            }
            return false;
        }
    }

    /// <summary>
    /// Extrae el primer nombre de un nombre completo
    /// </summary>
    private static string ObtenerPrimerNombre(string nombreCompleto)
    {
        if (string.IsNullOrWhiteSpace(nombreCompleto))
            return "usuario";

        var partes = nombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return partes.Length > 0 ? partes[0] : "usuario";
    }
}

