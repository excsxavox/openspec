using System.Collections.Generic;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Constantes;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using StackExchange.Redis;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Almacena y recupera respuestas JSON de consultas de incentivos por puntos en Redis.
/// </summary>
public sealed class ServicioRedisIncentivosPuntosRespuestaCache : IIncentivosPuntosRespuestaCachePuerto
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Crea el adaptador con el multiplexor Redis y el logger de aplicación.
    /// </summary>
    public ServicioRedisIncentivosPuntosRespuestaCache(
        IConnectionMultiplexer redis,
        ILoggerPort logger)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerCadenaAsync(string clave, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clave);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var db = _redis.GetDatabase();
            var valor = await db.StringGetAsync(clave).ConfigureAwait(false);
            return valor.HasValue ? valor.ToString() : null;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al leer caché Redis de incentivos por puntos.",
                ex,
                new Dictionary<string, string>
                {
                    { IncentivosPuntosCacheConstantes.NombrePropiedadLogClave, clave }
                });
            return null;
        }
    }

    /// <inheritdoc />
    public async Task GuardarCadenaAsync(
        string clave,
        string valorJson,
        TimeSpan tiempoDeVida,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clave);
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrEmpty(valorJson))
        {
            return;
        }

        try
        {
            var db = _redis.GetDatabase();
            await db.StringSetAsync(
                    clave,
                    valorJson,
                    tiempoDeVida,
                    When.Always,
                    CommandFlags.None)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al escribir caché Redis de incentivos por puntos.",
                ex,
                new Dictionary<string, string>
                {
                    { IncentivosPuntosCacheConstantes.NombrePropiedadLogClave, clave }
                });
        }
    }
}
