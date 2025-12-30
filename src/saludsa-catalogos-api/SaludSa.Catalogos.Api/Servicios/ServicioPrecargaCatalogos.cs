using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Api.Servicios;

/// <summary>
/// Servicio en background que precarga los catalogos automaticamente
/// al iniciar la aplicacion y los renueva periodicamente
/// </summary>
public class ServicioPrecargaCatalogos : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServicioPrecargaCatalogos> _logger;
    private readonly PrecargaOptions _options;

    public ServicioPrecargaCatalogos(
        IServiceProvider serviceProvider,
        ILogger<ServicioPrecargaCatalogos> logger,
        IOptions<PrecargaOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.HabilitarPrecargaAutomatica!.Value)
        {
            _logger.LogInformation("Precarga automatica deshabilitada por configuracion");
            return;
        }

        // Verificar si la renovación periódica está habilitada
        var habilitarRenovacionPeriodica = _options.HabilitarRenovacionPeriodica ?? true;
        
        if (!habilitarRenovacionPeriodica)
        {
            _logger.LogInformation(
                "Renovacion periodica deshabilitada por configuracion. " +
                "Solo se ejecutara la precarga inicial si Redis esta vacio.");
            return;
        }

        _logger.LogInformation(
            "Servicio de renovacion automatica iniciado. " +
            "Intervalo: {IntervaloHoras}h, " +
            "Limpiar cache antes: {LimpiarCache}",
            _options.IntervaloRenovacionHoras!.Value,
            _options.LimpiarCacheAntesDePrecarga!.Value);

        _logger.LogInformation(
            "NOTA: La precarga inicial ya se ejecuto en Program.cs. " +
            "Este servicio solo renovara el cache cada {Horas} horas.",
            _options.IntervaloRenovacionHoras!.Value);

        // Loop infinito de renovacion (sin delay inicial)
        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Proxima renovacion de catalogos en {Horas} horas (aproximadamente a las {Hora})",
                _options.IntervaloRenovacionHoras!.Value,
                DateTime.Now.Add(_options.IntervaloRenovacion).ToString("HH:mm:ss"));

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

        _logger.LogInformation("Servicio de renovacion automatica detenido");
    }

    private async Task EjecutarCicloPrecargaAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("========================================");
        _logger.LogInformation("Iniciando ciclo de renovacion automatica...");
        _logger.LogInformation("========================================");

        using var scope = _serviceProvider.CreateScope();

        try
        {
            var affinityCliente = scope.ServiceProvider.GetRequiredService<IServicioAffinityCliente>();
            var cache = scope.ServiceProvider.GetRequiredService<IServicioCache>();
            
            // 1. VERIFICAR DISPONIBILIDAD DE AFFINITY ANTES DE LIMPIAR CACHE
            _logger.LogInformation("Verificando disponibilidad de Affinity antes de limpiar cache...");
            
            try
            {
                // Timeout corto para no bloquear mucho tiempo (máximo 5 segundos)
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                cts.CancelAfter(TimeSpan.FromSeconds(5));
                
                await affinityCliente.AutenticarAsync(cts.Token);
                _logger.LogInformation("Affinity disponible. Procediendo con renovacion...");
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogWarning(ex, 
                    "Timeout al verificar Affinity (mayor a 5 segundos). ABORTANDO renovacion para preservar cache. " +
                    "Se reintentara en el proximo ciclo ({Horas}h)",
                    _options.IntervaloRenovacionHoras!.Value);
                return; // NO limpia el cache, preserva los datos existentes
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, 
                    "Affinity no disponible (autenticacion fallida). ABORTANDO renovacion para preservar cache. " +
                    "Se reintentara en el proximo ciclo ({Horas}h)",
                    _options.IntervaloRenovacionHoras!.Value);
                return; // NO limpia el cache, preserva los datos existentes
            }

            // 2. Si llegamos aquí, Affinity está disponible - ahora sí podemos limpiar con seguridad
            if (_options.LimpiarCacheAntesDePrecarga!.Value)
            {
                await LimpiarCacheAsync(cache, stoppingToken);
            }

            // 3. Ejecutar precarga (la autenticación ya está hecha, se reutiliza el token)
            var precargaCasoDeUso = scope.ServiceProvider
                .GetRequiredService<IPrecargarCatalogosCasoDeUso>();

            var resultado = await precargaCasoDeUso.EjecutarAsync(null, stoppingToken);

            _logger.LogInformation(
                "Renovacion automatica completada exitosamente: {Cantidad} catalogos actualizados",
                resultado.CatalogosActualizados);

            _logger.LogInformation("Catalogos renovados: {Catalogos}", 
                string.Join(", ", resultado.Catalogos.Take(10)) + 
                (resultado.Catalogos.Count > 10 ? $"... y {resultado.Catalogos.Count - 10} mas" : ""));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error en renovacion automatica. El cache NO fue limpiado para preservar datos existentes. " +
                "Se reintentara en el proximo ciclo ({Horas}h)",
                _options.IntervaloRenovacionHoras!.Value);
            // NO relanzamos la excepción - el cache se mantiene intacto
        }
    }

    private async Task LimpiarCacheAsync(IServicioCache cache, CancellationToken stoppingToken)
    {
        _logger.LogInformation("Limpiando cache de catalogos antes de precarga...");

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
                    _logger.LogWarning(ex, "Error al eliminar clave {Clave}", clave);
                }
            }

            // Nota: Las claves dinamicas (ciudades:*, planes:*, zonificacion:*) 
            // se sobreescribiran durante la precarga, no es necesario eliminarlas
            // ya que Redis las actualizara con el nuevo TTL

            _logger.LogInformation("Cache limpiado: {Cantidad} claves base eliminadas", clavesEliminadas);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al limpiar cache. Continuando con precarga...");
        }
    }
}



