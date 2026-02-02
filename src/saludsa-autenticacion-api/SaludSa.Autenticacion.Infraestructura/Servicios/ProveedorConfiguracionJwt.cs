using Microsoft.Extensions.Configuration;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Proveedor de configuración JWT que obtiene secretos desde Azure Key Vault
/// </summary>
public class ProveedorConfiguracionJwt : IProveedorConfiguracionJwt
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _logger;
    private string? _secretKey;
    private int? _accessTokenExpirationMinutes;
    private string? _issuer;
    private string? _audience;
    private int? _refreshTokenExpirationMinutes;
    private int? _sessionExpirationMinutes;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>
    /// Constructor del proveedor de configuración JWT
    /// </summary>
    /// <param name="servicioKeyVault">Servicio para acceso a Azure Key Vault</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ProveedorConfiguracionJwt(
        IServicioKeyVault servicioKeyVault,
        IConfiguration configuration,
        ILoggerPort logger)
    {
        _servicioKeyVault = servicioKeyVault;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene la clave secreta JWT desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Clave secreta JWT</returns>
    public async Task<string> ObtenerSecretKeyAsync()
    {
        if (_secretKey != null)
            return _secretKey;

        await _semaphore.WaitAsync();
        try
        {
            if (_secretKey != null)
                return _secretKey;

            _secretKey = await _servicioKeyVault.ObtenerSecretoAsync(_configuration["KeyVault:JwtSecretKey"] ?? "Affinity--JWT--SecretKey");
            
            return _secretKey;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener JWT SecretKey desde Key Vault, usando configuración local", ex);
            
            // Fallback a configuración local
            _secretKey = _configuration["Jwt:SecretKey"] 
                ?? throw new InvalidOperationException("Jwt:SecretKey no configurado");
            
            return _secretKey;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Obtiene los minutos de expiración del Access Token desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Minutos de expiración del Access Token</returns>
    public async Task<int> ObtenerAccessTokenExpirationMinutesAsync()
    {
        if (_accessTokenExpirationMinutes.HasValue)
            return _accessTokenExpirationMinutes.Value;

        await _semaphore.WaitAsync();
        try
        {
            if (_accessTokenExpirationMinutes.HasValue)
                return _accessTokenExpirationMinutes.Value;

            var secretName = _configuration["KeyVault:JwtAccessTokenExpirationMinutes"] ?? "AffinityV2--Jwt--AccessTokenExpirationMinutes";
            var valor = await _servicioKeyVault.ObtenerSecretoAsync(secretName);
            _accessTokenExpirationMinutes = int.Parse(valor);
            
            return _accessTokenExpirationMinutes.Value;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener AccessTokenExpirationMinutes desde Key Vault", ex);
            
            // Fallback a configuración local
            var valor = _configuration["Jwt:AccessTokenExpirationMinutes"] 
                ?? throw new InvalidOperationException("Jwt:AccessTokenExpirationMinutes no configurado");
            _accessTokenExpirationMinutes = int.Parse(valor);
            
            return _accessTokenExpirationMinutes.Value;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Obtiene el Issuer del token JWT desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Issuer del token JWT</returns>
    public async Task<string> ObtenerIssuerAsync()
    {
        if (_issuer != null)
            return _issuer;

        await _semaphore.WaitAsync();
        try
        {
            if (_issuer != null)
                return _issuer;

            var secretName = _configuration["KeyVault:JwtIssuer"] ?? "AffinityV2--Jwt--Issuer";
            _issuer = await _servicioKeyVault.ObtenerSecretoAsync(secretName);
            
            return _issuer;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener Issuer desde Key Vault, usando configuración local", ex);
            
            // Fallback a configuración local
            _issuer = _configuration["Jwt:Issuer"] 
                ?? throw new InvalidOperationException("Jwt:Issuer no configurado");
            
            return _issuer;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Obtiene el Audience del token JWT desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Audience del token JWT</returns>
    public async Task<string> ObtenerAudienceAsync()
    {
        if (_audience != null)
            return _audience;

        await _semaphore.WaitAsync();
        try
        {
            if (_audience != null)
                return _audience;

            var secretName = _configuration["KeyVault:JwtAudience"] ?? "AffinityV2--Jwt--Audience";
            _audience = await _servicioKeyVault.ObtenerSecretoAsync(secretName);
            
            return _audience;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener Audience desde Key Vault, usando configuración local", ex);
            
            // Fallback a configuración local
            _audience = _configuration["Jwt:Audience"] 
                ?? throw new InvalidOperationException("Jwt:Audience no configurado");
            
            return _audience;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Obtiene los minutos de expiración del Refresh Token desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Minutos de expiración del Refresh Token</returns>
    public async Task<int> ObtenerRefreshTokenExpirationMinutesAsync()
    {
        if (_refreshTokenExpirationMinutes.HasValue)
            return _refreshTokenExpirationMinutes.Value;

        await _semaphore.WaitAsync();
        try
        {
            if (_refreshTokenExpirationMinutes.HasValue)
                return _refreshTokenExpirationMinutes.Value;

            var secretName = _configuration["KeyVault:JwtRefreshTokenExpirationMinutes"] ?? "AffinityV2--Jwt--RefreshTokenExpirationMinutes";
            var valor = await _servicioKeyVault.ObtenerSecretoAsync(secretName);
            _refreshTokenExpirationMinutes = int.Parse(valor);
            
            return _refreshTokenExpirationMinutes.Value;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener RefreshTokenExpirationMinutes desde Key Vault", ex);
            
            // Fallback a configuración local
            var valor = _configuration["Jwt:RefreshTokenExpirationMinutes"] 
                ?? throw new InvalidOperationException("Jwt:RefreshTokenExpirationMinutes no configurado");
            _refreshTokenExpirationMinutes = int.Parse(valor);
            
            return _refreshTokenExpirationMinutes.Value;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Obtiene los minutos de expiración de la sesión desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Minutos de expiración de la sesión</returns>
    public async Task<int> ObtenerSessionExpirationMinutesAsync()
    {
        if (_sessionExpirationMinutes.HasValue)
            return _sessionExpirationMinutes.Value;

        await _semaphore.WaitAsync();
        try
        {
            if (_sessionExpirationMinutes.HasValue)
                return _sessionExpirationMinutes.Value;

            var secretName = _configuration["KeyVault:JwtSessionExpirationMinutes"] ?? "AffinityV2--Jwt--SessionExpirationMinutes";
            var valor = await _servicioKeyVault.ObtenerSecretoAsync(secretName);
            _sessionExpirationMinutes = int.Parse(valor);
            
            return _sessionExpirationMinutes.Value;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener SessionExpirationMinutes desde Key Vault", ex);
            
            // Fallback a configuración local
            var valor = _configuration["Jwt:SessionExpirationMinutes"] 
                ?? throw new InvalidOperationException("Jwt:SessionExpirationMinutes no configurado");
            _sessionExpirationMinutes = int.Parse(valor);
            
            return _sessionExpirationMinutes.Value;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}

