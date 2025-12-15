using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;
using StackExchange.Redis;

namespace SaludSa.Catalogos.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador para almacenamiento en Redis
/// </summary>
public class RedisCacheAdapter : ICachePort
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _database;
    private readonly ILogger<RedisCacheAdapter> _logger;

    public RedisCacheAdapter(
        IConnectionMultiplexer redis,
        ILogger<RedisCacheAdapter> logger)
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

            var resultado = JsonSerializer.Deserialize<T>(valor.ToString());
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

            var json = JsonSerializer.Serialize(valor);
            await _database.StringSetAsync(clave, json, expiracion);

            _logger.LogDebug("Valor guardado en Redis: {Clave}", clave);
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
}


