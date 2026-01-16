using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Api.Servicios;

/// <summary>
/// Servicio en background que precarga los catalogos automaticamente
/// al iniciar la aplicacion y los renueva periodicamente
/// </summary>
public class ServicioPrecargaCatalogos : BackgroundService
{
    private const string ClaveMensaje = "Mensaje";
    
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
        if (!_options.HabilitarPrecargaAutomatica!.Value)
        {
            return;
        }

        // Verificar si la renovación periódica está habilitada
        var habilitarRenovacionPeriodica = _options.HabilitarRenovacionPeriodica ?? true;
        
        if (!habilitarRenovacionPeriodica)
        {
            return;
        }

        // Loop infinito de renovacion (sin delay inicial)
        while (!stoppingToken.IsCancellationRequested)
        {

            try
            {
                await Task.Delay(_options.IntervaloRenovacion, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }

            if (stoppingToken.IsCancellationRequested)
                break;

            // Ejecutar renovacion (limpiar + precargar)
            await EjecutarCicloPrecargaAsync(stoppingToken);
        }

    }

    private async Task EjecutarCicloPrecargaAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();

        try
        {
            var affinityCliente = scope.ServiceProvider.GetRequiredService<IServicioAffinityCliente>();
            var cache = scope.ServiceProvider.GetRequiredService<IServicioCache>();
            
            // 1. VERIFICAR DISPONIBILIDAD DE AFFINITY ANTES DE LIMPIAR CACHE
            try
            {
                // Timeout corto para no bloquear mucho tiempo (máximo 5 segundos)
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                cts.CancelAfter(TimeSpan.FromSeconds(5));
                
                await affinityCliente.AutenticarAsync(cts.Token);
            }
            catch (TaskCanceledException ex)
            {
                _loggerEventGrid.Warning(
                    "Timeout al verificar Affinity. ABORTANDO renovacion para preservar cache",
                    new Dictionary<string, string>
                    {
                        { "Horas", _options.IntervaloRenovacionHoras!.Value.ToString() },
                        { ClaveMensaje, ex.Message }
                    });
                return; // NO limpia el cache, preserva los datos existentes
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning(
                    "Affinity no disponible. ABORTANDO renovacion para preservar cache",
                    new Dictionary<string, string>
                    {
                        { "Horas", _options.IntervaloRenovacionHoras!.Value.ToString() },
                        { ClaveMensaje, ex.Message }
                    });
                return; // NO limpia el cache, preserva los datos existentes
            }

            // 2. Si llegamos aquí, Affinity está disponible - ahora sí podemos limpiar con seguridad
            if (_options.LimpiarCacheAntesDePrecarga!.Value)
            {
                await LimpiarCacheAsync(cache, stoppingToken);
            }

            // 3. Ejecutar precarga (la autenticación ya está hecha, se reutiliza el token)
            var precargaCasoDeUso = scope.ServiceProvider
                .GetRequiredService<IPrecargarCatalogosCasoDeUso>() 
                ?? throw new InvalidOperationException("No se pudo obtener el servicio IPrecargarCatalogosCasoDeUso");

            await precargaCasoDeUso.EjecutarAsync(new object(), stoppingToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error en renovacion automatica. El cache NO fue limpiado para preservar datos existentes",
                ex,
                new Dictionary<string, string>
                {
                    { "Horas", _options.IntervaloRenovacionHoras!.Value.ToString() }
                });
            // NO relanzamos la excepción - el cache se mantiene intacto
        }
    }

    private async Task LimpiarCacheAsync(IServicioCache cache, CancellationToken stoppingToken)
    {
        try
        {
            // Lista de claves base de catalogos a limpiar
            var clavesBase = new[]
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

            var clavesEliminadas = 0;

            foreach (var clave in clavesBase)
            {
                if (stoppingToken.IsCancellationRequested)
                    break;

                try
                {
                    if (await cache.ExisteAsync(clave, stoppingToken))
                    {
                        await cache.EliminarAsync(clave, stoppingToken);
                        clavesEliminadas++;
                    }
                }
                catch (Exception ex)
                {
                    _loggerEventGrid.Warning(
                        "Error al eliminar clave",
                        new Dictionary<string, string>
                        {
                            { "Clave", clave },
                            { ClaveMensaje, ex.Message }
                        });
                }
            }

            // Nota: Las claves dinamicas (ciudades:*, planes:*, zonificacion:*) 
            // se sobreescribiran durante la precarga, no es necesario eliminarlas
            // ya que Redis las actualizara con el nuevo TTL
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al limpiar cache. Continuando con precarga",
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
        }
    }
}



