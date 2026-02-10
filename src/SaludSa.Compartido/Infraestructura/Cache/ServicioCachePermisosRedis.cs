using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;
using StackExchange.Redis;

namespace SaludSa.Compartido.Infraestructura.Cache;

/// <summary>
/// Implementación del servicio de cache de permisos usando Redis
/// </summary>
public class ServicioCachePermisosRedis : IServicioCachePermisos
{
    private const string PrefijoClave = "permisos:";
    
    private readonly IDatabase _database;
    private readonly ILoggerPort _logger;
    private readonly TimeSpan _ttlPorDefecto;
    
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Constructor del servicio de cache
    /// </summary>
    /// <param name="redis">Conexión multiplexer de Redis</param>
    /// <param name="logger">Logger para registro de eventos</param>
    /// <param name="ttlPorDefectoMinutos">TTL por defecto en minutos (default: 20 minutos)</param>
    public ServicioCachePermisosRedis(
        IConnectionMultiplexer redis,
        ILoggerPort logger,
        int ttlPorDefectoMinutos = 20)
    {
        _database = redis?.GetDatabase() ?? throw new ArgumentNullException(nameof(redis));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _ttlPorDefecto = TimeSpan.FromMinutes(ttlPorDefectoMinutos);
    }

    /// <summary>
    /// Construye la clave de Redis para un permiso específico
    /// </summary>
    private static string ConstruirClave(Guid idUsuario, string rutaApi)
    {
        // Normalizar ruta API para la clave (lowercase, sin espacios)
        var rutaNormalizada = rutaApi.ToLowerInvariant().Trim();
        return $"{PrefijoClave}{idUsuario}:{rutaNormalizada}";
    }

    /// <summary>
    /// Construye el patrón de clave para todos los permisos de un usuario
    /// </summary>
    private static string ConstruirPatronUsuario(Guid idUsuario)
    {
        return $"{PrefijoClave}{idUsuario}:*";
    }

    /// <summary>
    /// Obtiene el resultado de validación de permiso desde el cache
    /// </summary>
    public async Task<ResultadoPermisoCache?> ObtenerPermisoAsync(
        Guid idUsuario,
        string rutaApi,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var clave = ConstruirClave(idUsuario, rutaApi);
            var valor = await _database.StringGetAsync(clave);

            if (!valor.HasValue)
            {
                return null;
            }

            var resultado = JsonSerializer.Deserialize<ResultadoPermisoCache>(
                valor.ToString(),
                JsonSerializerOptions);

            if (resultado == null)
            {
                return null;
            }

            // Verificar si el cache ha expirado
            if (resultado.ExpiraEn < DateTime.UtcNow)
            {
                // Eliminar clave expirada
                await _database.KeyDeleteAsync(clave);
                return null;
            }

            return resultado;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener permiso del cache para usuario {idUsuario} en ruta {rutaApi}",
                ex);
            
            // En caso de error, retornar null para que se consulte gRPC
            return null;
        }
    }

    /// <summary>
    /// Guarda el resultado de validación de permiso en el cache
    /// </summary>
    public async Task GuardarPermisoAsync(
        Guid idUsuario,
        string rutaApi,
        ResultadoValidacionPermiso resultado,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var clave = ConstruirClave(idUsuario, rutaApi);
            var ttlFinal = ttl ?? _ttlPorDefecto;
            var ahora = DateTime.UtcNow;

            var cacheResultado = new ResultadoPermisoCache
            {
                Permitido = resultado.Permitido,
                Permiso = resultado.Permiso,
                Mensaje = resultado.Mensaje,
                Timestamp = ahora,
                ExpiraEn = ahora.Add(ttlFinal)
            };

            var json = JsonSerializer.Serialize(cacheResultado, JsonSerializerOptions);
            await _database.StringSetAsync(clave, json, ttlFinal);

            _logger.Info(
                $"Permiso guardado en cache para usuario {idUsuario} en ruta {rutaApi}. Permitido: {resultado.Permitido}, TTL: {ttlFinal.TotalMinutes:F2} minutos");
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al guardar permiso en cache para usuario {idUsuario} en ruta {rutaApi}",
                ex);
            
            // No lanzar excepción: el cache es opcional, la validación puede continuar sin él
        }
    }

    /// <summary>
    /// Invalida todos los permisos cacheados de un usuario
    /// </summary>
    public async Task InvalidarPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var patron = ConstruirPatronUsuario(idUsuario);
            var endpoints = _database.Multiplexer.GetEndPoints();
            
            if (endpoints.Length == 0)
            {
                return;
            }

            var server = _database.Multiplexer.GetServer(endpoints[0]);
            var clavesEliminadas = 0L;
            const int batchSize = 100;

            // Usar SCAN para obtener claves (compatible con Azure Redis Cache)
            var keys = server.Keys(_database.Database, patron, pageSize: batchSize);
            var keysList = new List<RedisKey>();

            foreach (var key in keys)
            {
                cancellationToken.ThrowIfCancellationRequested();
                keysList.Add(key);

                if (keysList.Count >= batchSize)
                {
                    var eliminadas = await _database.KeyDeleteAsync(keysList.ToArray());
                    clavesEliminadas += eliminadas;
                    keysList.Clear();
                    await Task.Delay(50, cancellationToken);
                }
            }

            // Eliminar las claves restantes
            if (keysList.Count > 0)
            {
                var eliminadas = await _database.KeyDeleteAsync(keysList.ToArray());
                clavesEliminadas += eliminadas;
            }

            _logger.Info(
                $"Permisos del usuario {idUsuario} invalidados en cache. Claves eliminadas: {clavesEliminadas}");
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al invalidar permisos del usuario {idUsuario} en cache",
                ex);
            
            // No lanzar excepción: la invalidación es opcional
        }
    }

    /// <summary>
    /// Invalida un permiso específico cacheado de un usuario
    /// </summary>
    public async Task InvalidarPermisoEspecificoAsync(
        Guid idUsuario,
        string rutaApi,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var clave = ConstruirClave(idUsuario, rutaApi);
            var eliminado = await _database.KeyDeleteAsync(clave);

            _logger.Info(
                $"Permiso específico invalidado en cache para usuario {idUsuario} en ruta {rutaApi}. Eliminado: {eliminado}");
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al invalidar permiso específico en cache para usuario {idUsuario} en ruta {rutaApi}",
                ex);
            
            // No lanzar excepción: la invalidación es opcional
        }
    }
}
