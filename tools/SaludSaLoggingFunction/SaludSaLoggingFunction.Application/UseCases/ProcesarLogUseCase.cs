using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.LoggingFunction.Domain.Ports;
using Azure.Data.Tables;
using System.Text.Json;

namespace SaludSa.LoggingFunction.Application.UseCases;

/// <summary>
/// Caso de uso para procesar eventos de logging.
/// Envía a Application Insights y persiste en Table Storage.
/// </summary>
public class ProcesarLogUseCase
{
    private readonly TelemetryClient _telemetryClient;
    private readonly ITableStoragePort? _tableStorage;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProcesarLogUseCase> _logger;
    private readonly string _logTableName;
    private readonly bool _persistLogsInTableStorage;

    public ProcesarLogUseCase(
        TelemetryClient telemetryClient,
        ITableStoragePort? tableStorage,
        IConfiguration configuration,
        ILogger<ProcesarLogUseCase> logger)
    {
        _telemetryClient = telemetryClient;
        _tableStorage = tableStorage;
        _configuration = configuration;
        _logger = logger;

        _logTableName = _configuration["LogTableName"] ?? "LogsOperacionales";
        _persistLogsInTableStorage = bool.Parse(_configuration["PersistirLogsEnTableStorage"] ?? "false");
    }

    public async Task HandleAsync(LogEvento logEvento)
    {
        try
        {
            // 1. Enviar a Application Insights
            TrackToApplicationInsights(logEvento);

            // 2. Persistir en Azure Table Storage (si está habilitado)
            if (_persistLogsInTableStorage && _tableStorage != null)
            {
                await PersistToTableStorage(logEvento);
            }
            else if (_persistLogsInTableStorage && _tableStorage == null)
            {
                _logger.LogWarning("La persistencia de logs en Table Storage está habilitada, pero ITableStoragePort no está disponible.");
            }

            _logger.LogInformation("Log procesado. Nivel: {Nivel}, Servicio: {ServicioOrigen}, CorrelacionId: {CorrelacionId}", 
                logEvento.Nivel, logEvento.ServicioOrigen, logEvento.CorrelacionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar log. Nivel: {Nivel}, Servicio: {ServicioOrigen}, CorrelacionId: {CorrelacionId}", 
                logEvento.Nivel, logEvento.ServicioOrigen, logEvento.CorrelacionId);
            _telemetryClient.TrackException(ex);
        }
    }

    private void TrackToApplicationInsights(LogEvento logEvento)
    {
        var properties = new Dictionary<string, string>
        {
            { "ServicioOrigen", logEvento.ServicioOrigen },
            { "CorrelacionId", logEvento.CorrelacionId },
            { "Usuario", logEvento.Usuario ?? "N/A" },
            { "IpCliente", logEvento.IpCliente ?? "N/A" }
        };

        if (logEvento.Propiedades != null)
        {
            foreach (var prop in logEvento.Propiedades)
            {
                properties[$"CustomProperty_{prop.Key}"] = prop.Value;
            }
        }

        switch (logEvento.Nivel.ToUpper())
        {
            case "INFO":
                _telemetryClient.TrackTrace(logEvento.Mensaje, SeverityLevel.Information, properties);
                break;
            case "WARNING":
                _telemetryClient.TrackTrace(logEvento.Mensaje, SeverityLevel.Warning, properties);
                break;
            case "ERROR":
                var exceptionTelemetry = new ExceptionTelemetry(new Exception(logEvento.Mensaje))
                {
                    Message = logEvento.Mensaje,
                    SeverityLevel = SeverityLevel.Error
                };
                exceptionTelemetry.Properties.Add("StackTrace", logEvento.StackTrace ?? "N/A");
                foreach (var prop in properties) 
                    exceptionTelemetry.Properties.Add(prop.Key, prop.Value);
                _telemetryClient.TrackException(exceptionTelemetry);
                break;
            case "DEBUG":
                _telemetryClient.TrackTrace(logEvento.Mensaje, SeverityLevel.Verbose, properties);
                break;
            default:
                _telemetryClient.TrackTrace(logEvento.Mensaje, SeverityLevel.Information, properties);
                break;
        }
    }

    private async Task PersistToTableStorage(LogEvento logEvento)
    {
        var entity = new TableEntity(
            partitionKey: $"{logEvento.ServicioOrigen}-{logEvento.FechaEvento:yyyyMM}",
            rowKey: logEvento.CorrelacionId ?? Guid.NewGuid().ToString()
        )
        {
            { "Nivel", logEvento.Nivel },
            { "Mensaje", logEvento.Mensaje },
            { "ServicioOrigen", logEvento.ServicioOrigen },
            { "CorrelacionId", logEvento.CorrelacionId },
            { "FechaEvento", logEvento.FechaEvento },
            { "Usuario", logEvento.Usuario ?? "N/A" },
            { "IpCliente", logEvento.IpCliente ?? "N/A" },
            { "Excepcion", logEvento.Excepcion ?? "N/A" },
            { "StackTrace", logEvento.StackTrace ?? "N/A" }
        };

        if (logEvento.Propiedades != null)
        {
            var propiedadesJson = JsonSerializer.Serialize(logEvento.Propiedades);
            entity.Add("Propiedades", propiedadesJson);
        }

        await _tableStorage!.UpsertEntityAsync(_logTableName, entity);
    }
}


