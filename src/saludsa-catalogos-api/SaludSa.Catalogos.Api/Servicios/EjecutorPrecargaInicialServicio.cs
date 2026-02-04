using Microsoft.Extensions.DependencyInjection;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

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
    private readonly ILoggerPort _loggerEventGrid;

    public EjecutorPrecargaInicialServicio(
        IServiceScope scope,
        IServicioCache cache,
        IServicioEstadoPrecarga precargaEstado,
        ILoggerPort loggerEventGrid)
    {
        _scope = scope ?? throw new ArgumentNullException(nameof(scope));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _precargaEstado = precargaEstado ?? throw new ArgumentNullException(nameof(precargaEstado));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la precarga inicial con lock distribuido para evitar
    /// que múltiples pods precarguen simultáneamente
    /// </summary>
    public async Task EjecutarPrecargaConLockAsync(CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info("Redis vacio. Ejecutando precarga inicial con lock distribuido...", new Dictionary<string, string>());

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
            _loggerEventGrid.Info("Precarga inicial completada exitosamente", new Dictionary<string, string>());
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
                _loggerEventGrid.Warning(
                    "Error al liberar el lock de precarga",
                    new Dictionary<string, string>
                    {
                        { "ExceptionMessage", ex.Message },
                        { "ExceptionType", ex.GetType().Name }
                    });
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
                _loggerEventGrid.Info("Precarga completada por otro pod. Estado marcado como completado.", new Dictionary<string, string>());
                break;
            }

            intentos++;
        }

        if (intentos >= MaxIntentosEspera)
        {
            _loggerEventGrid.Warning("Se agotaron los intentos esperando la precarga de otro pod. El microservicio continuará sin precarga.", new Dictionary<string, string>());
        }
    }
}
