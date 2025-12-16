using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

namespace SaludSa.Catalogos.Api.Servicios;

/// <summary>
/// Servicio en background que precarga los catalogos automaticamente
/// al iniciar la aplicacion y los renueva periodicamente
/// </summary>
public class PrecargaCatalogosHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PrecargaCatalogosHostedService> _logger;
    private readonly PrecargaOptions _options;

    public PrecargaCatalogosHostedService(
        IServiceProvider serviceProvider,
        ILogger<PrecargaCatalogosHostedService> logger,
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

        _logger.LogInformation(
            "Servicio de precarga automatica iniciado. " +
            "Delay inicial: {DelaySegundos}s, " +
            "Intervalo renovacion: {IntervaloHoras}h, " +
            "Limpiar cache: {LimpiarCache}",
            _options.DelayInicialSegundos!.Value,
            _options.IntervaloRenovacionHoras!.Value,
            _options.LimpiarCacheAntesDePrecarga!.Value);

        // Esperar a que la aplicacion este lista
        _logger.LogInformation("Esperando {Segundos} segundos antes de iniciar precarga...", 
            _options.DelayInicialSegundos!.Value);
        
        try
        {
            await Task.Delay(_options.DelayInicial, stoppingToken);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        // Loop infinito de precarga y renovacion
        while (!stoppingToken.IsCancellationRequested)
        {
            await EjecutarCicloPrecargaAsync(stoppingToken);

            if (stoppingToken.IsCancellationRequested)
                break;

            _logger.LogInformation(
                "Proxima renovacion de catalogos en {Horas} horas (a las {Hora})",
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
        }

        _logger.LogInformation("Servicio de precarga automatica detenido");
    }

    private async Task EjecutarCicloPrecargaAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("========================================");
        _logger.LogInformation("Iniciando ciclo de precarga automatica...");
        _logger.LogInformation("========================================");

        using var scope = _serviceProvider.CreateScope();

        try
        {
            // 1. Limpiar cache si esta configurado
            if (_options.LimpiarCacheAntesDePrecarga!.Value)
            {
                var cache = scope.ServiceProvider.GetRequiredService<ICachePort>();
                await LimpiarCacheAsync(cache, stoppingToken);
            }

            // 2. Ejecutar precarga
            var precargaCasoDeUso = scope.ServiceProvider
                .GetRequiredService<PrecargarCatalogosCasoDeUso>();

            var resultado = await precargaCasoDeUso.EjecutarAsync(stoppingToken);

            _logger.LogInformation(
                "Precarga automatica completada exitosamente: {Cantidad} catalogos actualizados",
                resultado.CatalogosActualizados);

            _logger.LogInformation("Catalogos precargados: {Catalogos}", 
                string.Join(", ", resultado.Catalogos.Take(10)) + 
                (resultado.Catalogos.Count > 10 ? $"... y {resultado.Catalogos.Count - 10} mas" : ""));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error en precarga automatica. Se reintentara en el proximo ciclo ({Horas}h)",
                _options.IntervaloRenovacionHoras!.Value);
        }
    }

    private async Task LimpiarCacheAsync(ICachePort cache, CancellationToken stoppingToken)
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

