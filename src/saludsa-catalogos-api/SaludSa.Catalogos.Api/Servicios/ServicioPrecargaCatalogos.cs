using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Api.Servicios;

/// <summary>
/// Servicio en background: precarga a la hora configurada (Ecuador).
/// Flujo invertido: obtiene datos de Affinity y solo entonces limpia y guarda en Redis.
/// Si falla, reintenta en ReintentoPrecargaMinutos.
/// </summary>
public class ServicioPrecargaCatalogos : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly PrecargaOptions _options;

    public ServicioPrecargaCatalogos(
        IServiceProvider serviceProvider,
        ILoggerPort loggerEventGrid,
        IOptions<PrecargaOptions> options)
    {
        _serviceProvider = serviceProvider;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var horaPrecarga = _options.ObtenerHoraPrecargaDiariaUtc();
        if (!horaPrecarga.HasValue)
            return;

        await EjecutarCicloPrecargaProgramadaAsync(horaPrecarga.Value, stoppingToken).ConfigureAwait(false);
    }

    private static DateTime ObtenerProximaEjecucionUtcEcuador(DateTime ahoraUtc, TimeOnly horaPrecarga)
    {
        const int EcuadorOffsetUtcHoras = 5;
        var hoyUtc = ahoraUtc.Date;
        var siguienteUtc = hoyUtc
            .AddHours(horaPrecarga.Hour)
            .AddMinutes(horaPrecarga.Minute)
            .AddSeconds(horaPrecarga.Second)
            .AddHours(EcuadorOffsetUtcHoras);
        if (ahoraUtc >= siguienteUtc)
            siguienteUtc = siguienteUtc.AddDays(1);
        return siguienteUtc;
    }

    /// <summary>
    /// Espera hasta la próxima hora de ejecución. Devuelve false si la espera fue cancelada.
    /// </summary>
    private async Task<bool> EsperarHastaProximaEjecucionAsync(TimeSpan delay, CancellationToken stoppingToken)
    {
        if (delay <= TimeSpan.Zero)
            return true;

        try
        {
            await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException ex)
        {
            _loggerEventGrid.Error(
                "Precarga: espera cancelada (servicio detenido o token cancelado).",
                ex,
                new Dictionary<string, string> { { "Mensaje", ex.Message } });
            return false;
        }
    }

    /// <summary>
    /// Ejecuta un ciclo de precarga con lock: ejecuta con reintentos y libera lock en finally.
    /// </summary>
    private async Task EjecutarCicloConLockAsync(
        IServicioCache cache,
        string claveLockPrecarga,
        string lockValue,
        TimeSpan reintentoMinutos,
        CancellationToken stoppingToken)
    {
        try
        {
            await EjecutarCicloConReintentosAsync(reintentoMinutos, stoppingToken).ConfigureAwait(false);
        }
        finally
        {
            await LiberarLockPrecargaAsync(cache, claveLockPrecarga, lockValue, stoppingToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Ejecuta el ciclo de precarga reintentando cada ReintentoPrecargaMinutos hasta éxito o cancelación.
    /// </summary>
    private async Task EjecutarCicloConReintentosAsync(TimeSpan reintentoMinutos, CancellationToken stoppingToken)
    {
        var exito = false;
        while (!exito && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                await EjecutarCicloPrecargaAsync(stoppingToken).ConfigureAwait(false);
                exito = true;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Precarga falló. Se reintentará en ReintentoPrecargaMinutos",
                    ex,
                    new Dictionary<string, string> { { "ReintentoMinutos", (_options.ReintentoPrecargaMinutos ?? 15).ToString() } });

                var esperaCancelada = await EsperarReintentoAsync(reintentoMinutos, stoppingToken).ConfigureAwait(false);
                if (esperaCancelada)
                {
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Espera el tiempo de reintento. Devuelve true si la espera fue cancelada.
    /// </summary>
    private async Task<bool> EsperarReintentoAsync(TimeSpan reintentoMinutos, CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(reintentoMinutos, stoppingToken).ConfigureAwait(false);
            return false;
        }
        catch (OperationCanceledException ex)
        {
            _loggerEventGrid.Error( "Precarga: espera cancelada (servicio detenido o token cancelado).", ex);
            return true;
        }
    }

    /// <summary>
    /// Libera el lock de precarga en Redis; registra error si falla.
    /// </summary>
    private async Task LiberarLockPrecargaAsync(
        IServicioCache cache,
        string claveLockPrecarga,
        string lockValue,
        CancellationToken stoppingToken)
    {
        try
        {
            await cache.LiberarLockAsync(claveLockPrecarga, lockValue, stoppingToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al liberar lock de precarga en Redis", ex);
        }
    }

    private async Task EjecutarCicloPrecargaProgramadaAsync(TimeOnly horaPrecarga, CancellationToken stoppingToken)
    {
        const int tiempoExpiracionLockMinutos = 5;
        const string claveLockPrecarga = "affinity:precarga:lock";
        var reintentoMinutos = TimeSpan.FromMinutes(_options.ReintentoPrecargaMinutos ?? 15);

        while (!stoppingToken.IsCancellationRequested)
        {
            var ahora = DateTime.UtcNow;
            var siguienteEjecucion = ObtenerProximaEjecucionUtcEcuador(ahora, horaPrecarga);
            var delay = siguienteEjecucion - ahora;

            var esperaCompletada = await EsperarHastaProximaEjecucionAsync(delay, stoppingToken).ConfigureAwait(false);
            if (!esperaCompletada || stoppingToken.IsCancellationRequested)
                break;

            using var scope = _serviceProvider.CreateScope();
            var cache = scope.ServiceProvider.GetRequiredService<IServicioCache>();
            var lockValue = Guid.NewGuid().ToString();
            var lockExpiracion = TimeSpan.FromMinutes(tiempoExpiracionLockMinutos);

            var obtuveLock = await cache.IntentarObtenerLockAsync(claveLockPrecarga, lockValue, lockExpiracion, stoppingToken).ConfigureAwait(false);
            if (!obtuveLock)
                continue;

            await EjecutarCicloConLockAsync(cache, claveLockPrecarga, lockValue, reintentoMinutos, stoppingToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Flujo invertido: obtiene datos de Affinity; por cada catálogo que retorna valores, limpia la clave y guarda (en PrecargarCatalogosCasoDeUso).
    /// No se limpia cache antes: solo se limpia cada clave cuando ya tenemos nuevos datos.
    /// </summary>
    private async Task EjecutarCicloPrecargaAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();

        var affinityCliente = scope.ServiceProvider.GetRequiredService<IServicioAffinityCliente>();

        var timeoutAffinitySegundos = _options.TimeoutAffinitySegundos ?? 15;
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutAffinitySegundos));
            await affinityCliente.AutenticarAsync(cts.Token);
        }
        catch (OperationCanceledException ex)
        {
            _loggerEventGrid.Error(
                "Timeout o cancelación al verificar Affinity", ex);
            throw new TimeoutException("Timeout al verificar Affinity", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Affinity no disponible", ex);
            throw new InvalidOperationException("Affinity no disponible", ex);
        }

        var precargaCasoDeUso = scope.ServiceProvider.GetRequiredService<IPrecargarCatalogosCasoDeUso>();
        await precargaCasoDeUso.EjecutarAsync(new object(), stoppingToken);

        var precargaEstado = scope.ServiceProvider.GetRequiredService<IServicioEstadoPrecarga>();
        precargaEstado.MarcarCompletada();
    }
}
