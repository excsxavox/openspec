using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;


namespace SaludSa.Compartido.Logging.KeyVault;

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

    /// <inheritdoc />
    public async Task<IEnumerable<string>> ListarSecretosAsync()
    {
        try
        {
            _logger.LogInformation("Listando secretos de Key Vault");
            var secretos = new List<string>();
            
            await foreach (var secretProperties in _secretClient.GetPropertiesOfSecretsAsync())
            {
                secretos.Add(secretProperties.Name);
            }
            
            _logger.LogInformation("Se encontraron {Cantidad} secretos", secretos.Count);
            return secretos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al listar secretos de Key Vault");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> EstablecerSecretoAsync(string nombreSecreto, string valor)
    {
        if (string.IsNullOrWhiteSpace(nombreSecreto))
            throw new ArgumentException("El nombre del secreto es requerido", nameof(nombreSecreto));
        
        if (string.IsNullOrWhiteSpace(valor))
            throw new ArgumentException("El valor del secreto es requerido", nameof(valor));

        try
        {
            _logger.LogInformation("Estableciendo secreto '{Nombre}' en Key Vault", nombreSecreto);
            await _secretClient.SetSecretAsync(nombreSecreto, valor);
            
            // Limpiar caché si existe
            var cacheKey = $"kv_{nombreSecreto}";
            _cache.Remove(cacheKey);
            
            _logger.LogInformation("Secreto '{Nombre}' establecido exitosamente", nombreSecreto);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al establecer secreto '{Nombre}' en Key Vault", nombreSecreto);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> EliminarSecretoAsync(string nombreSecreto)
    {
        if (string.IsNullOrWhiteSpace(nombreSecreto))
            throw new ArgumentException("El nombre del secreto es requerido", nameof(nombreSecreto));

        try
        {
            _logger.LogInformation("Eliminando secreto '{Nombre}' de Key Vault", nombreSecreto);
            var operation = await _secretClient.StartDeleteSecretAsync(nombreSecreto);
            await operation.WaitForCompletionAsync();
            
            // Limpiar caché
            var cacheKey = $"kv_{nombreSecreto}";
            _cache.Remove(cacheKey);
            
            _logger.LogInformation("Secreto '{Nombre}' eliminado exitosamente", nombreSecreto);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar secreto '{Nombre}' de Key Vault", nombreSecreto);
            return false;
        }
    }

    /// <summary>
    /// Crea la credencial apropiada según la configuración y el entorno.
    /// - Local: Usa credenciales de aplicación de Entra ID (ClientId, ClientSecret, TenantId)
    /// - Azure: Usa Managed Identity cuando UsarManagedIdentity es true
    /// </summary>
    private Azure.Core.TokenCredential CrearCredencial()
    {
        // Detectar si estamos en Azure (App Service, VM, etc.)
        var estaEnAzure = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")) ||
                          !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MSI_ENDPOINT")) ||
                          !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IDENTITY_ENDPOINT"));

        // Si estamos en Azure y UsarManagedIdentity es true, usar Managed Identity
        if (estaEnAzure && _opciones.UsarManagedIdentity)
        {
            _logger.LogInformation("Entorno Azure detectado. Usando Managed Identity para autenticación con Key Vault");
            return new ManagedIdentityCredential();
        }

        // En desarrollo local: usar credenciales de aplicación de Entra ID (requeridas)
        if (!string.IsNullOrWhiteSpace(_opciones.ClientId) && 
            !string.IsNullOrWhiteSpace(_opciones.ClientSecret) && 
            !string.IsNullOrWhiteSpace(_opciones.TenantId))
        {
            _logger.LogInformation("Usando autenticación con credenciales de aplicación de Entra ID (Client Secret)");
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
            ExcludeInteractiveBrowserCredential = true
        });
    }
}

