using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Logging.Abstractions;
using System;


namespace SaludSa.Compartido.Logging.KeyVault;

/// <summary>
/// Implementación del servicio de Azure Key Vault con soporte para caché y múltiples métodos de autenticación
/// </summary>
public class ServicioKeyVault : IServicioKeyVault
{
    private const string MensajeNombreSecretoRequerido = "El nombre del secreto es requerido";
    private const string MensajeValorSecretoRequerido = "El valor del secreto es requerido";
    private const string MensajeUrlKeyVaultRequerida = "La URL del Key Vault es requerida";

    private readonly SecretClient _secretClient;
    private readonly IMemoryCache _cache;
    private readonly OpcionesKeyVault _opciones;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioKeyVault(
        IOptions<OpcionesKeyVault> opciones,
        IMemoryCache cache,
        ILoggerPort loggerEventGrid)
    {
        _opciones = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));

        if (string.IsNullOrWhiteSpace(_opciones.UrlKeyVault))
            throw new ArgumentException(MensajeUrlKeyVaultRequerida, nameof(opciones));

        var credencial = CrearCredencial();
        _secretClient = new SecretClient(new Uri(_opciones.UrlKeyVault), credencial);
    }

    /// <inheritdoc />
    public async Task<string> ObtenerSecretoAsync(string nombreSecreto)
    {
        if (string.IsNullOrWhiteSpace(nombreSecreto))
            throw new ArgumentException(MensajeNombreSecretoRequerido, nameof(nombreSecreto));

        var resultado = await ObtenerSecretoONuloAsync(nombreSecreto);

        if (resultado is null)
            throw new KeyNotFoundException($"El secreto '{nombreSecreto}' no fue encontrado en Key Vault");

        return resultado;
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerSecretoONuloAsync(string nombreSecreto)
    {
        if (string.IsNullOrWhiteSpace(nombreSecreto))
            throw new ArgumentException(MensajeNombreSecretoRequerido, nameof(nombreSecreto));

        var cacheKey = $"kv_{nombreSecreto}";

        // Verificar caché primero
        if (_opciones.TiempoCacheSegundos > 0 && _cache.TryGetValue(cacheKey, out string? valorCache))
        {
            return valorCache;
        }

        try
        {

            var respuesta = await _secretClient.GetSecretAsync(nombreSecreto);
            var valor = respuesta.Value.Value;

            // Almacenar en caché si está habilitado
            if (_opciones.TiempoCacheSegundos > 0)
            {
                var opcionesCache = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromSeconds(_opciones.TiempoCacheSegundos));

                _cache.Set(cacheKey, valor, opcionesCache);
            }

            return valor;
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener secreto de Key Vault",
                ex,
                new Dictionary<string, string>
                {
                    { "Nombre", nombreSecreto }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, string>> ObtenerSecretosAsync(IEnumerable<string> nombresSecretos)
    {
        ArgumentNullException.ThrowIfNull(nombresSecretos);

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
            var secretos = new List<string>();

            await foreach (var secretProperties in _secretClient.GetPropertiesOfSecretsAsync())
            {
                secretos.Add(secretProperties.Name);
            }

            return secretos;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al listar secretos de Key Vault",
                ex,
                new Dictionary<string, string>());
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> EstablecerSecretoAsync(string nombreSecreto, string valor)
    {
        if (string.IsNullOrWhiteSpace(nombreSecreto))
            throw new ArgumentException(MensajeNombreSecretoRequerido, nameof(nombreSecreto));

        if (string.IsNullOrWhiteSpace(valor))
            throw new ArgumentException(MensajeValorSecretoRequerido, nameof(valor));

        try
        {
            await _secretClient.SetSecretAsync(nombreSecreto, valor);

            // Limpiar caché si existe
            var cacheKey = $"kv_{nombreSecreto}";
            _cache.Remove(cacheKey);

            return true;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al establecer secreto en Key Vault",
                ex,
                new Dictionary<string, string>
                {
                    { "Nombre", nombreSecreto }
                });
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> EliminarSecretoAsync(string nombreSecreto)
    {
        if (string.IsNullOrWhiteSpace(nombreSecreto))
            throw new ArgumentException(MensajeNombreSecretoRequerido, nameof(nombreSecreto));

        try
        {
            var operation = await _secretClient.StartDeleteSecretAsync(nombreSecreto);
            await operation.WaitForCompletionAsync();

            // Limpiar caché
            var cacheKey = $"kv_{nombreSecreto}";
            _cache.Remove(cacheKey);

            return true;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al eliminar secreto de Key Vault",
                ex,
                new Dictionary<string, string>
                {
                    { "Nombre", nombreSecreto }
                });
            return false;
        }
    }

    /// <summary>
    /// Crea la credencial apropiada según la configuración y el entorno.
    /// - Azure: Usa Managed Identity automáticamente (desde App Service/API Management)
    /// - Local: Usa credenciales de aplicación de Entra ID (ClientId, ClientSecret, TenantId) si están configuradas
    /// - Fallback: DefaultAzureCredential (Azure CLI, Visual Studio, etc.)
    /// </summary>
    private Azure.Core.TokenCredential CrearCredencial()
    {
        // Detectar si estamos en Azure (App Service, VM, etc.)
        var estaEnAzure = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")) ||
                          !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MSI_ENDPOINT")) ||
                          !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IDENTITY_ENDPOINT"));

        // Si estamos en Azure, usar Managed Identity directamente (desde App Service/API Management)
        // No requiere configuración de credenciales de Entra ID
        if (estaEnAzure)
        {
            return new ManagedIdentityCredential();
        }

        // En desarrollo local: usar credenciales de aplicación de Entra ID si están configuradas
        if (!string.IsNullOrWhiteSpace(_opciones.ClientId) &&
            !string.IsNullOrWhiteSpace(_opciones.ClientSecret) &&
            !string.IsNullOrWhiteSpace(_opciones.TenantId))
        {
            return new ClientSecretCredential(
                _opciones.TenantId,
                _opciones.ClientId,
                _opciones.ClientSecret);
        }

        // Si NO estamos en Azure y no hay credenciales configuradas, usar DefaultAzureCredential
        // DefaultAzureCredential intenta múltiples métodos de autenticación (Azure CLI, Visual Studio, etc.)
        return new DefaultAzureCredential(new DefaultAzureCredentialOptions
        {
            ExcludeInteractiveBrowserCredential = true
        });
    }
}

