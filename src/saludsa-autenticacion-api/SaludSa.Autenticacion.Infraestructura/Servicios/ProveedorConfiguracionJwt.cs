using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Proveedor de configuración JWT que obtiene secretos desde Azure Key Vault
/// </summary>
public class ProveedorConfiguracionJwt
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProveedorConfiguracionJwt> _logger;
    private string? _secretKey;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public ProveedorConfiguracionJwt(
        IServicioKeyVault servicioKeyVault,
        IConfiguration configuration,
        ILogger<ProveedorConfiguracionJwt> logger)
    {
        _servicioKeyVault = servicioKeyVault;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> ObtenerSecretKeyAsync()
    {
        if (_secretKey != null)
            return _secretKey;

        await _semaphore.WaitAsync();
        try
        {
            if (_secretKey != null)
                return _secretKey;

            _logger.LogInformation("Obteniendo JWT SecretKey desde Key Vault");
            
            _secretKey = await _servicioKeyVault.ObtenerSecretoAsync(_configuration["KeyVault:JwtSecretKey"] ?? "Affinity--JWT--SecretKey");
            
            _logger.LogInformation("JWT SecretKey obtenida exitosamente desde Key Vault");
            
            return _secretKey;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al obtener JWT SecretKey desde Key Vault, usando configuración local");
            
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
}

