using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using StackExchange.Redis;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Servicio para almacenamiento en Redis
/// </summary>
public class ServicioCacheRedis : IServicioCache
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _database;
    private readonly ILogger<ServicioCacheRedis> _logger;

    public ServicioCacheRedis(
        IConnectionMultiplexer redis,
        ILogger<ServicioCacheRedis> logger)
    {
        _redis = redis;
        _database = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<T?> ObtenerAsync<T>(string clave, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Obteniendo de Redis: {Clave}", clave);

            var valor = await _database.StringGetAsync(clave);
            
            if (!valor.HasValue)
            {
                _logger.LogDebug("Clave no encontrada en Redis: {Clave}", clave);
                return default;
            }

            // Deserializar con case-insensitive para compatibilidad con JSON de Affinity
            var opciones = new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            };
            
            var resultado = JsonSerializer.Deserialize<T>(valor.ToString(), opciones);
            _logger.LogDebug("Valor obtenido de Redis: {Clave}", clave);
            
            return resultado;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener de Redis: {Clave}", clave);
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
            _logger.LogDebug("Guardando en Redis: {Clave}, expiración: {Expiracion}", 
                clave, expiracion?.ToString() ?? "sin expiración");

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

            _logger.LogDebug("Valor guardado en Redis: {Clave}, tamaño: {Tamano} bytes", 
                clave, json.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar en Redis: {Clave}", clave);
            throw;
        }
    }

    public async Task<bool> ExisteAsync(string clave, CancellationToken cancellationToken = default)
    {
        try
        {
            var existe = await _database.KeyExistsAsync(clave);
            _logger.LogDebug("Verificando existencia en Redis: {Clave}, existe: {Existe}", clave, existe);
            return existe;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar existencia en Redis: {Clave}", clave);
            throw;
        }
    }

    public async Task EliminarAsync(string clave, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Eliminando de Redis: {Clave}", clave);
            await _database.KeyDeleteAsync(clave);
            _logger.LogDebug("Clave eliminada de Redis: {Clave}", clave);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar de Redis: {Clave}", clave);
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
            _logger.LogDebug("Intentando obtener lock distribuido: {Clave}", clave);
            
            // SET clave valor NX EX segundos
            // NX = Solo si NO existe (Not eXists)
            var obtuvoLock = await _database.StringSetAsync(
                clave, 
                valor, 
                expiracion, 
                when: When.NotExists);
            
            if (obtuvoLock)
            {
                _logger.LogInformation("Lock distribuido obtenido: {Clave}, expira en {Segundos}s", 
                    clave, expiracion.TotalSeconds);
            }
            else
            {
                _logger.LogDebug("Lock distribuido ya existe: {Clave}", clave);
            }
            
            return obtuvoLock;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al intentar obtener lock: {Clave}", clave);
            throw;
        }
    }

    public async Task LiberarLockAsync(string clave, string valor, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Liberando lock distribuido: {Clave}", clave);
            
            // Script Lua para liberar el lock de forma atómica
            // Solo elimina si el valor coincide (para no eliminar el lock de otro pod)
            var script = @"
                if redis.call('get', KEYS[1]) == ARGV[1] then
                    return redis.call('del', KEYS[1])
                else
                    return 0
                end";
            
            var resultado = await _database.ScriptEvaluateAsync(
                script, 
                new RedisKey[] { clave }, 
                new RedisValue[] { valor });
            
            if ((int)resultado == 1)
            {
                _logger.LogInformation("Lock distribuido liberado: {Clave}", clave);
            }
            else
            {
                _logger.LogWarning("Lock distribuido no se pudo liberar (valor no coincide o ya expiró): {Clave}", clave);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al liberar lock: {Clave}", clave);
            throw;
        }
    }

    public async Task<string?> ObtenerRawAsync(string clave, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Obteniendo valor raw de Redis: {Clave}", clave);

            var valor = await _database.StringGetAsync(clave);
            
            if (!valor.HasValue)
            {
                _logger.LogDebug("Clave no encontrada en Redis: {Clave}", clave);
                return null;
            }

            _logger.LogDebug("Valor raw obtenido de Redis: {Clave}", clave);
            return valor.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener valor raw de Redis: {Clave}", clave);
            throw;
        }
    }
}


