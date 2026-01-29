using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Api.Servicios;

/// <summary>
/// Servicio responsable de ejecutar la precarga inicial de catálogos
/// con soporte para lock distribuido en entornos multi-pod
/// </summary>
public class EjecutorPrecargaInicialServicio
{
    private const string ClaveReferenciaCache = "affinity:catalogos:provincias";
    private const string ClaveLockPrecarga = "affinity:precarga:lock";
    private const int TiempoExpiracionLockMinutos = 5;
    private const int MaxIntentosEspera = 40;
    private const int IntervaloEsperaSegundos = 5;

    private readonly IServiceScope _scope;
    private readonly IServicioCache _cache;
    private readonly IServicioEstadoPrecarga _precargaEstado;
    private readonly ILogger _logger;

    public EjecutorPrecargaInicialServicio(
        IServiceScope scope,
        IServicioCache cache,
        IServicioEstadoPrecarga precargaEstado,
        ILogger logger)
    {
        _scope = scope ?? throw new ArgumentNullException(nameof(scope));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _precargaEstado = precargaEstado ?? throw new ArgumentNullException(nameof(precargaEstado));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la precarga inicial con lock distribuido para evitar
    /// que múltiples pods precarguen simultáneamente
    /// </summary>
    public async Task EjecutarPrecargaConLockAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("========================================\nRedis vacio. Ejecutando precarga inicial con lock distribuido...\n========================================");

        // Intentar obtener lock distribuido (solo un pod precargará)
        var lockValue = Guid.NewGuid().ToString();
        var lockExpiracion = TimeSpan.FromMinutes(TiempoExpiracionLockMinutos);

        var obtuveLock = await _cache.IntentarObtenerLockAsync(
            ClaveLockPrecarga, 
            lockValue, 
            lockExpiracion, 
            cancellationToken);

        if (obtuveLock)
        {
            await EjecutarPrecargaConLockObtenidoAsync(lockValue, cancellationToken);
        }
        else
        {
            await EsperarPrecargaDeOtroPodAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Ejecuta la precarga cuando este pod obtuvo el lock
    /// </summary>
    private async Task EjecutarPrecargaConLockObtenidoAsync(
        string lockValue,
        CancellationToken cancellationToken)
    {
        try
        {
            // Este pod ganó el lock, él hace la precarga
            var precargaCasoDeUso = _scope.ServiceProvider
                .GetRequiredService<IPrecargarCatalogosCasoDeUso>();

            var solicitudPrecarga = new object();
            await precargaCasoDeUso.EjecutarAsync(solicitudPrecarga, cancellationToken);

            _precargaEstado.MarcarCompletada();
            _logger.LogInformation("Precarga inicial completada exitosamente");
        }
        finally
        {
            // Liberar el lock siempre, incluso si hubo un error
            try
            {
                await _cache.LiberarLockAsync(ClaveLockPrecarga, lockValue, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al liberar el lock de precarga");
            }
        }
    }

    /// <summary>
    /// Espera a que otro pod complete la precarga
    /// </summary>
    private async Task EsperarPrecargaDeOtroPodAsync(CancellationToken cancellationToken)
    {
        // Otro pod está precargando, esperamos a que termine
        var intentos = 0;

        while (intentos < MaxIntentosEspera)
        {
            await Task.Delay(TimeSpan.FromSeconds(IntervaloEsperaSegundos), cancellationToken);

            if (await _cache.ExisteAsync(ClaveReferenciaCache, cancellationToken))
            {
                _precargaEstado.MarcarCompletada();
                _logger.LogInformation("Precarga completada por otro pod. Estado marcado como completado.");
                break;
            }

            intentos++;
        }

        if (intentos >= MaxIntentosEspera)
        {
            _logger.LogWarning("Se agotaron los intentos esperando la precarga de otro pod. El microservicio continuará sin precarga.");
        }
    }
}
