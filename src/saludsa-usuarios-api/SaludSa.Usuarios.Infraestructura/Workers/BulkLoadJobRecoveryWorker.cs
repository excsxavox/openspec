using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.Workers;

/// <summary>
/// Worker que ejecuta periódicamente la recuperación de jobs atascados en cola
/// </summary>
public class BulkLoadJobRecoveryWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BulkLoadJobRecoveryWorker> _logger;
    private readonly TimeSpan _periodoEjecucion = TimeSpan.FromMinutes(2); // Ejecutar cada 2 minutos
    private readonly int _minutosTimeout = 5; // Considerar atascado si está más de 5 minutos en cola

    public BulkLoadJobRecoveryWorker(
        IServiceProvider serviceProvider,
        ILogger<BulkLoadJobRecoveryWorker> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("=== BulkLoadJobRecoveryWorker iniciado ===");
        _logger.LogInformation("Período de ejecución: {Periodo} minutos", _periodoEjecucion.TotalMinutes);
        _logger.LogInformation("Timeout para considerar job atascado: {Timeout} minutos", _minutosTimeout);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var bulkLoadJobService = scope.ServiceProvider.GetRequiredService<BulkLoadJobService>();

                var cantidadReintentados = await bulkLoadJobService.ReintentarJobsAtascadosAsync(
                    _minutosTimeout,
                    stoppingToken);

                if (cantidadReintentados > 0)
                {
                    _logger.LogInformation("Recovery worker: Reintentados {Count} jobs atascados", cantidadReintentados);
                }

                await Task.Delay(_periodoEjecucion, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("BulkLoadJobRecoveryWorker recibió señal de cancelación");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en BulkLoadJobRecoveryWorker");
                // Continuar ejecutando aunque haya un error
                await Task.Delay(_periodoEjecucion, stoppingToken);
            }
        }

        _logger.LogInformation("BulkLoadJobRecoveryWorker detenido");
    }
}
