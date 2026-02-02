using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.KeyVault;
using System.Collections.Concurrent;

namespace SaludSa.Digitalizacion.Infraestructura.Servicios;

/// <summary>
/// Factory para gestionar múltiples conexiones de Blob Storage
/// Permite trabajar con diferentes cuentas de Azure Storage según el nombre del secreto en Key Vault
/// </summary>
public interface IBlobStorageConnectionFactory
{
    /// <summary>
    /// Obtiene un BlobServiceClient para la conexión especificada
    /// </summary>
    /// <param name="nombreSecretoKeyVault">Nombre del secreto en Key Vault (opcional, si es null usa la conexión por defecto).
    /// El nombre debe ser exactamente como está almacenado en Key Vault.</param>
    /// <returns>BlobServiceClient configurado para la conexión especificada</returns>
    Task<BlobServiceClient> ObtenerClienteAsync(string? nombreSecretoKeyVault = null);
}

public class BlobStorageConnectionFactory : IBlobStorageConnectionFactory
{
    private readonly IConfiguration _configuration;
    private readonly IServicioKeyVault _keyVault;
    private readonly ILogger<BlobStorageConnectionFactory> _logger;
    private readonly ConcurrentDictionary<string, BlobServiceClient> _clientesCache = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public BlobStorageConnectionFactory(
        IConfiguration configuration,
        IServicioKeyVault keyVault,
        ILogger<BlobStorageConnectionFactory> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _keyVault = keyVault ?? throw new ArgumentNullException(nameof(keyVault));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<BlobServiceClient> ObtenerClienteAsync(string? nombreSecretoKeyVault = null)
    {
        // Si no se especifica nombre del secreto, usar la conexión por defecto
        var claveCache = nombreSecretoKeyVault ?? "default";

        // Verificar si ya existe en caché
        if (_clientesCache.TryGetValue(claveCache, out var clienteExistente))
        {
            return clienteExistente;
        }

        // Crear nuevo cliente de forma thread-safe
        await _semaphore.WaitAsync();
        try
        {
            // Doble verificación después de adquirir el lock
            if (_clientesCache.TryGetValue(claveCache, out clienteExistente))
            {
                return clienteExistente;
            }

            var connectionString = await ObtenerCadenaConexionAsync(nombreSecretoKeyVault);
            var nuevoCliente = new BlobServiceClient(connectionString);

            _clientesCache.TryAdd(claveCache, nuevoCliente);
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Cliente de Blob Storage creado para secreto Key Vault: {NombreSecreto}",
                    claveCache);
            }

            return nuevoCliente;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task<string> ObtenerCadenaConexionAsync(string? nombreSecretoKeyVault)
    {
        // Si no se especifica nombre del secreto, usar la configuración por defecto
        if (string.IsNullOrWhiteSpace(nombreSecretoKeyVault))
        {
            return await ObtenerConexionPorDefectoAsync();
        }

        // El nombreSecretoKeyVault se interpreta directamente como el nombre del secreto en Key Vault
        // Primero intentar obtener desde Key Vault usando el nombre tal cual
        try
        {
            var connectionString = await _keyVault.ObtenerSecretoAsync(nombreSecretoKeyVault);
            
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Cadena de conexión obtenida desde Key Vault con secreto: {NombreSecreto}", nombreSecretoKeyVault);
                }
                return connectionString;
            }
        }
        catch (KeyNotFoundException ex)
        {
            // Si no se encuentra en Key Vault, intentar buscar en configuración local como fallback
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(ex, "No se encontró el secreto '{NombreSecreto}' en Key Vault, intentando configuración local", nombreSecretoKeyVault);
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error al obtener secreto '{NombreSecreto}' desde Key Vault, intentando configuración local", nombreSecretoKeyVault);
            }
        }

        // Fallback: Buscar en configuración local
        // Formato esperado: AzureStorage:BlobStorage:Connections:{nombreSecretoKeyVault}:ConnectionString
        var connectionStringLocal = _configuration[$"AzureStorage:BlobStorage:Connections:{nombreSecretoKeyVault}:ConnectionString"];

        if (!string.IsNullOrWhiteSpace(connectionStringLocal))
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Usando cadena de conexión local para: {NombreSecreto}", nombreSecretoKeyVault);
            }
            return connectionStringLocal;
        }

        // Si no se encuentra ni en Key Vault ni en configuración local, lanzar excepción
        throw new InvalidOperationException(
            $"No se encontró la cadena de conexión para el secreto '{nombreSecretoKeyVault}'. " +
            $"Verifica que el secreto exista en Key Vault con ese nombre exacto o configura una cadena de conexión en appsettings.json bajo 'AzureStorage:BlobStorage:Connections:{nombreSecretoKeyVault}:ConnectionString'.");
    }

    private async Task<string> ObtenerConexionPorDefectoAsync()
    {
        // Primero intentar obtener la cadena de conexión directamente (desarrollo local)
        var connectionStringLocal = _configuration["AzureStorage:BlobStorage:ConnectionString"];

        if (!string.IsNullOrWhiteSpace(connectionStringLocal))
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Usando cadena de conexión local por defecto");
            }
            return connectionStringLocal;
        }

        // Si no hay cadena local, intentar obtener desde Key Vault
        var secretName = _configuration["KeyVault:BlobStorageConnectionSecretName"]
            ?? "AzureStorage--BlobStorage--ConnectionString";

        try
        {
            var connectionString = await _keyVault.ObtenerSecretoAsync(secretName);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"No se encontró el secreto '{secretName}' en Key Vault o está vacío. " +
                    "Verifica que el Key Vault esté configurado correctamente o agrega 'AzureStorage:BlobStorage:ConnectionString' en appsettings.json para desarrollo local.");
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Cadena de conexión por defecto obtenida desde Key Vault");
            }
            return connectionString;
        }
        catch (KeyNotFoundException)
        {
            throw new InvalidOperationException(
                $"No se pudo obtener la cadena de conexión de Blob Storage. " +
                $"Para desarrollo local, agrega 'AzureStorage:BlobStorage:ConnectionString' en appsettings.json. " +
                $"Para producción, configura el secreto '{secretName}' en Key Vault.");
        }
    }
}
