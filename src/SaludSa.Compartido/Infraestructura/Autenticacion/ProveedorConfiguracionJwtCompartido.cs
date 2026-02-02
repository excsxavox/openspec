using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.Infraestructura.Autenticacion;

/// <summary>
/// Proveedor de configuración JWT compartido que obtiene valores desde Azure Key Vault.
/// Implementación para uso en todos los microservicios.
/// </summary>
public class ProveedorConfiguracionJwtCompartido : IProveedorConfiguracionJwt
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _logger;
    private string? _secretKey;
    private string? _issuer;
    private string? _audience;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>
    /// Constructor del proveedor de configuración JWT compartido
    /// </summary>
    /// <param name="servicioKeyVault">Servicio para acceso a Azure Key Vault</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ProveedorConfiguracionJwtCompartido(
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

            var secretName = _configuration["KeyVault:JwtSecretKey"] 
                ?? throw new InvalidOperationException("KeyVault:JwtSecretKey no configurado");
            _secretKey = await _servicioKeyVault.ObtenerSecretoAsync(secretName);
            
            return _secretKey;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener JWT SecretKey desde Key Vault", ex);
            throw new InvalidOperationException("No se pudo obtener JWT SecretKey desde Key Vault", ex);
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

            var secretName = _configuration["KeyVault:JwtIssuer"] 
                ?? throw new InvalidOperationException("KeyVault:JwtIssuer no configurado");
            _issuer = await _servicioKeyVault.ObtenerSecretoAsync(secretName);
            
            return _issuer;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener Issuer desde Key Vault", ex);
            throw;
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

            var secretName = _configuration["KeyVault:JwtAudience"] 
                ?? throw new InvalidOperationException("KeyVault:JwtAudience no configurado");
            _audience = await _servicioKeyVault.ObtenerSecretoAsync(secretName);
            
            return _audience;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener Audience desde Key Vault", ex);
            throw new InvalidOperationException("No se pudo obtener JWT Audience desde Key Vault", ex);
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
