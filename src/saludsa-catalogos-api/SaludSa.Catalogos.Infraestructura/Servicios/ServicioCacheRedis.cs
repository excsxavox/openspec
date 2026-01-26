using System.Collections.Generic;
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
    private const string JsonLength = "JsonLength";
    private const string Patron = "Patron";
    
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
            _loggerEventGrid.Info(
                "Iniciando guardado en Redis",
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave },
                    { "TipoValor", typeof(T).Name },
                    { "Expiracion", expiracion?.ToString() ?? "null" }
                });

            string json;
            
            // Si ya es un string (JSON raw), guardarlo directamente
            if (valor is string strValor)
            {
                json = strValor;
                _loggerEventGrid.Info(
                    "Valor es string, usando directamente",
                    new Dictionary<string, string>
                    {
                        { ClaveLogRedis, clave },
                        { JsonLength, json?.Length.ToString() ?? "null" }
                    });
            }
            else
            {
                // Serializar otros tipos
                json = JsonSerializer.Serialize(valor);
                _loggerEventGrid.Info(
                    "Valor serializado a JSON",
                    new Dictionary<string, string>
                    {
                        { ClaveLogRedis, clave },
                        { JsonLength, json?.Length.ToString() ?? "null" },
                        { "TipoOriginal", typeof(T).Name }
                    });
            }
            
            // Validar que el JSON no esté vacío
            if (string.IsNullOrWhiteSpace(json))
            {
                _loggerEventGrid.Warning(
                    "Intento de guardar valor vacío en Redis - ABORTANDO",
                    new Dictionary<string, string>
                    {
                        { ClaveLogRedis, clave },
                        { "TipoValor", typeof(T).Name },
                        { "ValorEsNull", EqualityComparer<T>.Default.Equals(valor, default).ToString() }
                    });
                return; // No guardar valores vacíos
            }
            
            _loggerEventGrid.Info(
                "Ejecutando StringSetAsync",
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave },
                    { JsonLength, json.Length.ToString() },
                    { "Primeros100Chars", json.Length > 100 ? json.Substring(0, 100) : json }
                });
            
            // Guardar y verificar que se guardó correctamente
            var guardado = await _database.StringSetAsync(clave, json, expiracion);
            
            _loggerEventGrid.Info(
                "StringSetAsync completado",
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave },
                    { "Resultado", guardado.ToString() }
                });
            
            if (!guardado)
            {
                _loggerEventGrid.Error(
                    "StringSetAsync retornó FALSE - NO SE GUARDÓ",
                    null,
                    new Dictionary<string, string>
                    {
                        { ClaveLogRedis, clave },
                        { JsonLength, json.Length.ToString() },
                        { "Expiracion", expiracion?.ToString() ?? "null" }
                    });
                return;
            }
            
            // Esperar un momento para que Azure Redis Cache procese
            await Task.Delay(100, cancellationToken);
            
            // Verificar que realmente se guardó (especialmente importante para Azure Redis Cache)
            var verificado = await _database.KeyExistsAsync(clave);
            
            if (!verificado)
            {
                _loggerEventGrid.Error(
                    "CLAVE NO EXISTE después de guardar - PROBLEMA DE CONEXIÓN CON AZURE REDIS CACHE",
                    null,
                    new Dictionary<string, string>
                    {
                        { ClaveLogRedis, clave },
                        { JsonLength, json.Length.ToString() },
                        { "StringSetResultado", guardado.ToString() },
                        { "KeyExistsResultado", verificado.ToString() }
                    });
                
                // Intentar leer el valor para ver si está ahí
                var valorLeido = await _database.StringGetAsync(clave);
                _loggerEventGrid.Info(
                    "Valor leído después de guardar",
                    new Dictionary<string, string>
                    {
                        { ClaveLogRedis, clave },
                        { "HasValue", valorLeido.HasValue.ToString() },
                        { "ValorLength", valorLeido.HasValue ? valorLeido.ToString().Length.ToString() : "0" }
                    });
            }
            else
            {
                // Leer el valor para confirmar que tiene contenido
                var valorLeido = await _database.StringGetAsync(clave);
                if (valorLeido.HasValue)
                {
                    var valorLength = valorLeido.ToString().Length;
                    var coincide = valorLength == json.Length;
                    
                    _loggerEventGrid.Info(
                        "Guardado exitoso y verificado",
                        new Dictionary<string, string>
                        {
                            { ClaveLogRedis, clave },
                            { "ValorLength", valorLength.ToString() },
                            { "CoincideConOriginal", coincide.ToString() }
                        });
                }
                else
                {
                    _loggerEventGrid.Error(
                        "Clave existe pero valor está vacío",
                        null,
                        new Dictionary<string, string>
                        {
                            { ClaveLogRedis, clave }
                        });
                }
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "EXCEPCIÓN al guardar en Redis",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogRedis, clave },
                    { "TipoValor", typeof(T).Name },
                    { "MensajeError", ex.Message },
                    { "TipoExcepcion", ex.GetType().Name }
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

    public async Task<long> LimpiarPorPatronAsync(string patron, CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoints = _database.Multiplexer.GetEndPoints();
            if (endpoints.Length == 0)
            {
                throw new InvalidOperationException("No hay endpoints disponibles en Redis");
            }
            var server = _database.Multiplexer.GetServer(endpoints[0]);
            var clavesEliminadas = 0L;
            const int batchSize = 100; // Tamaño de lote más pequeño para Azure Redis Cache

            // Para Azure Redis Cache, usar Keys() que internamente usa SCAN
            // El método Keys() de StackExchange.Redis usa SCAN internamente, que es compatible con Azure Redis Cache
            var keys = server.Keys(_database.Database, patron, pageSize: batchSize);
            var keysList = new List<RedisKey>();

            // Recopilar todas las claves en lotes
            foreach (var key in keys)
            {
                cancellationToken.ThrowIfCancellationRequested();
                keysList.Add(key);

                // Procesar en lotes para evitar sobrecarga de memoria y Azure Redis Cache
                if (keysList.Count >= batchSize)
                {
                    var eliminadas = await _database.KeyDeleteAsync(keysList.ToArray());
                    clavesEliminadas += eliminadas;
                    keysList.Clear();
                    
                    // Pequeña pausa para no sobrecargar Azure Redis Cache
                    await Task.Delay(50, cancellationToken);
                }
            }

            // Eliminar las claves restantes
            if (keysList.Count > 0)
            {
                var eliminadas = await _database.KeyDeleteAsync(keysList.ToArray());
                clavesEliminadas += eliminadas;
            }

            _loggerEventGrid.Info(
                "Claves eliminadas de Redis",
                new Dictionary<string, string>
                {
                    { Patron, patron },
                    { "TotalEliminadas", clavesEliminadas.ToString() }
                });

            return clavesEliminadas;
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Warning(
                "Operación de limpieza cancelada",
                new Dictionary<string, string>
                {
                    { "Patron", patron }
                });
            throw;
        }
        catch (Exception ex)
        {
            // Si falla con KEYS (puede estar deshabilitado en Azure Redis Cache), intentar método alternativo
            if (ex.Message.Contains("KEYS") || ex.Message.Contains("not allowed") || ex.Message.Contains("command"))
            {
                _loggerEventGrid.Warning(
                    "Comando KEYS no disponible en Azure Redis Cache, usando método alternativo",
                    new Dictionary<string, string>
                    {
                        { Patron, patron },
                        { "Error", ex.Message }
                    });
                
                // Método alternativo: eliminar claves conocidas directamente
                // Esto requiere conocer las claves específicas, pero es más seguro para Azure Redis Cache
                return await LimpiarClavesConocidasAsync(patron);
            }

            _loggerEventGrid.Error(
                "Error al limpiar Redis por patrón",
                ex,
                new Dictionary<string, string>
                {
                    { "Patron", patron }
                });
            throw;
        }
    }

    /// <summary>
    /// Método alternativo para limpiar claves cuando KEYS no está disponible (Azure Redis Cache)
    /// Elimina las claves conocidas de catálogos directamente
    /// </summary>
    private async Task<long> LimpiarClavesConocidasAsync(string patron)
    {
        // Si el patrón es para catálogos de Affinity, eliminar las claves conocidas
        if (patron.StartsWith("affinity:catalogos"))
        {
            var clavesConocidas = new[]
            {
                "affinity:catalogos:provincias",
                "affinity:catalogos:generos",
                "affinity:catalogos:tiposIdentificacion",
                "affinity:catalogos:empresas",
                "affinity:catalogos:estructurasPyme",
                "affinity:catalogos:partesPyme",
                "affinity:catalogos:materialesPyme",
                "affinity:catalogos:aceptacionesPyme",
                "affinity:catalogos:tiposCuenta",
                "affinity:catalogos:periodicidadesPago"
            };

            var clavesEliminadas = 0L;
            var keysToDelete = new List<RedisKey>();

            // Agregar claves conocidas
            foreach (var clave in clavesConocidas)
            {
                if (await _database.KeyExistsAsync(clave))
                {
                    keysToDelete.Add(clave);
                }
            }

            // Eliminar en lotes
            if (keysToDelete.Count > 0)
            {
                clavesEliminadas = await _database.KeyDeleteAsync(keysToDelete.ToArray());
            }

            // Nota: Las claves dinámicas (ciudades:*, planes:*, zonificacion:*) 
            // se eliminarán cuando expiren naturalmente o se pueden limpiar manualmente

            _loggerEventGrid.Info(
                "Claves conocidas eliminadas de Redis (método alternativo)",
                new Dictionary<string, string>
                {
                    { Patron, patron },
                    { "TotalEliminadas", clavesEliminadas.ToString() },
                    { "Metodo", "ClavesConocidas" }
                });

            return clavesEliminadas;
        }

        // Para otros patrones, no podemos hacer mucho sin KEYS
        _loggerEventGrid.Warning(
            "No se pueden limpiar claves con patrón desconocido sin comando KEYS",
            new Dictionary<string, string>
            {
                { "Patron", patron }
            });

        return 0;
    }
}


