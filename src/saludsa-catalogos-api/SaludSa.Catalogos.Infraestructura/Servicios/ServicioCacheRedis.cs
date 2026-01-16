using System.Text.Json;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using StackExchange.Redis;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Servicio para almacenamiento en Redis
/// </summary>
public class ServicioCacheRedis : IServicioCache
{
    private const string ClaveLogRedis = "Clave";
    
    private readonly IDatabase _database;
    private readonly ILoggerPort _loggerEventGrid;
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ServicioCacheRedis(
        IConnectionMultiplexer redis,
        ILoggerPort loggerEventGrid)
    {
        _database = redis.GetDatabase();
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<T?> ObtenerAsync<T>(string clave, CancellationToken cancellationToken = default)
    {
        try
        {
            var valor = await _database.StringGetAsync(clave);
            
            if (!valor.HasValue)
            {
                return default;
            }

            // Deserializar con case-insensitive para compatibilidad con JSON de Affinity
            var resultado = JsonSerializer.Deserialize<T>(valor.ToString(), JsonSerializerOptions);
            
            return resultado;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener de Redis",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave }
                });
            throw;
        }
    }

    public async Task GuardarAsync<T>(
        string clave, 
        T valor, 
        TimeSpan? expiracion = null, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            string json;
            
            // Si ya es un string (JSON raw), guardarlo directamente
            if (valor is string strValor)
            {
                json = strValor;
            }
            else
            {
                // Serializar otros tipos
                json = JsonSerializer.Serialize(valor);
            }
            
            await _database.StringSetAsync(clave, json, expiracion);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al guardar en Redis",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave }
                });
            throw;
        }
    }

    public async Task<bool> ExisteAsync(string clave, CancellationToken cancellationToken = default)
    {
        try
        {
            var existe = await _database.KeyExistsAsync(clave);
            return existe;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar existencia en Redis",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave }
                });
            throw;
        }
    }

    public async Task EliminarAsync(string clave, CancellationToken cancellationToken = default)
    {
        try
        {
            await _database.KeyDeleteAsync(clave);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al eliminar de Redis",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave }
                });
            throw;
        }
    }

    public async Task<bool> IntentarObtenerLockAsync(
        string clave, 
        string valor, 
        TimeSpan expiracion, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            // SET clave valor NX EX segundos
            // NX = Solo si NO existe (Not eXists)
            var obtuvoLock = await _database.StringSetAsync(
                clave, 
                valor, 
                expiracion, 
                when: When.NotExists);
            
            return obtuvoLock;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al intentar obtener lock",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave }
                });
            throw;
        }
    }

    public async Task LiberarLockAsync(string clave, string valor, CancellationToken cancellationToken = default)
    {
        try
        {
            // Script Lua para liberar el lock de forma atómica
            // Solo elimina si el valor coincide (para no eliminar el lock de otro pod)
            var script = @"
                if redis.call('get', KEYS[1]) == ARGV[1] then
                    return redis.call('del', KEYS[1])
                else
                    return 0
                end";
            
            await _database.ScriptEvaluateAsync(
                script, 
                new RedisKey[] { clave }, 
                new RedisValue[] { valor });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al liberar lock",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave }
                });
            throw;
        }
    }

    public async Task<string?> ObtenerRawAsync(string clave, CancellationToken cancellationToken = default)
    {
        try
        {
            var valor = await _database.StringGetAsync(clave);
            
            if (!valor.HasValue)
            {
                return null;
            }

            return valor.ToString();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener valor raw de Redis",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave }
                });
            throw;
        }
    }
}


