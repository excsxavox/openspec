using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de Azure Key Vault con soporte para caché y múltiples métodos de autenticación
/// </summary>
public class ServicioKeyVault : IServicioKeyVault
{
    private readonly SecretClient _secretClient;
    private readonly IMemoryCache _cache;
    private readonly OpcionesKeyVault _opciones;
    private readonly ILogger<ServicioKeyVault> _logger;

    public ServicioKeyVault(
        IOptions<OpcionesKeyVault> opciones,
        IMemoryCache cache,
        ILogger<ServicioKeyVault> logger)
    {
        _opciones = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        if (string.IsNullOrWhiteSpace(_opciones.UrlKeyVault))
            throw new ArgumentException("La URL del Key Vault es requerida", nameof(opciones));

        var credencial = CrearCredencial();
        _secretClient = new SecretClient(new Uri(_opciones.UrlKeyVault), credencial);
        
        _logger.LogInformation("Servicio de Key Vault inicializado para: {Url}", _opciones.UrlKeyVault);
    }

    /// <inheritdoc />
    public async Task<string> ObtenerSecretoAsync(string nombreSecreto)
    {
        if (string.IsNullOrWhiteSpace(nombreSecreto))
            throw new ArgumentException("El nombre del secreto es requerido", nameof(nombreSecreto));

        var resultado = await ObtenerSecretoONuloAsync(nombreSecreto);
        
        if (resultado is null)
            throw new KeyNotFoundException($"El secreto '{nombreSecreto}' no fue encontrado en Key Vault");

        return resultado;
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerSecretoONuloAsync(string nombreSecreto)
    {
        if (string.IsNullOrWhiteSpace(nombreSecreto))
            throw new ArgumentException("El nombre del secreto es requerido", nameof(nombreSecreto));

        var cacheKey = $"kv_{nombreSecreto}";

        // Verificar caché primero
        if (_opciones.TiempoCacheSegundos > 0 && _cache.TryGetValue(cacheKey, out string? valorCache))
        {
            _logger.LogDebug("Secreto '{Nombre}' obtenido de caché", nombreSecreto);
            return valorCache;
        }

        try
        {
            _logger.LogDebug("Obteniendo secreto '{Nombre}' de Key Vault", nombreSecreto);
            
            var respuesta = await _secretClient.GetSecretAsync(nombreSecreto);
            var valor = respuesta.Value.Value;

            // Almacenar en caché si está habilitado
            if (_opciones.TiempoCacheSegundos > 0)
            {
                var opcionesCache = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromSeconds(_opciones.TiempoCacheSegundos));
                
                _cache.Set(cacheKey, valor, opcionesCache);
                _logger.LogDebug("Secreto '{Nombre}' almacenado en caché por {Segundos}s", 
                    nombreSecreto, _opciones.TiempoCacheSegundos);
            }

            return valor;
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogWarning("Secreto '{Nombre}' no encontrado en Key Vault", nombreSecreto);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener secreto '{Nombre}' de Key Vault", nombreSecreto);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, string>> ObtenerSecretosAsync(IEnumerable<string> nombresSecretos)
    {
        if (nombresSecretos is null)
            throw new ArgumentNullException(nameof(nombresSecretos));

        var resultados = new Dictionary<string, string>();
        var tareas = nombresSecretos.Select(async nombre =>
        {
            var valor = await ObtenerSecretoONuloAsync(nombre);
            return (nombre, valor);
        });

        var resultadosTareas = await Task.WhenAll(tareas);
        
        foreach (var (nombre, valor) in resultadosTareas)
        {
            if (valor is not null)
            {
                resultados[nombre] = valor;
            }
        }

        _logger.LogDebug("Obtenidos {Cantidad} de {Total} secretos solicitados", 
            resultados.Count, nombresSecretos.Count());

        return resultados;
    }

    /// <inheritdoc />
    public async Task<bool> ExisteSecretoAsync(string nombreSecreto)
    {
        var valor = await ObtenerSecretoONuloAsync(nombreSecreto);
        return valor is not null;
    }

    /// <summary>
    /// Crea la credencial apropiada según la configuración
    /// </summary>
    private Azure.Core.TokenCredential CrearCredencial()
    {
        // Si se proporciona Client ID y Client Secret, usar ClientSecretCredential (para desarrollo local)
        if (!string.IsNullOrWhiteSpace(_opciones.ClientId) && 
            !string.IsNullOrWhiteSpace(_opciones.ClientSecret) && 
            !string.IsNullOrWhiteSpace(_opciones.TenantId))
        {
            _logger.LogInformation("Usando autenticación con Client Credentials (Service Principal)");
            return new ClientSecretCredential(
                _opciones.TenantId,
                _opciones.ClientId,
                _opciones.ClientSecret);
        }

        // Para Managed Identity o DefaultAzureCredential
        if (_opciones.UsarManagedIdentity)
        {
            _logger.LogInformation("Usando Managed Identity para autenticación con Key Vault");
            return new ManagedIdentityCredential();
        }

        // DefaultAzureCredential intenta múltiples métodos (Environment, Managed Identity, Visual Studio, etc.)
        _logger.LogInformation("Usando DefaultAzureCredential para autenticación con Key Vault");
        return new DefaultAzureCredential(new DefaultAzureCredentialOptions
        {
            ExcludeInteractiveBrowserCredential = true,
            ExcludeSharedTokenCacheCredential = true
        });
    }
}

