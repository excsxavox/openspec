using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.LoggingFunction.Application.Ports;
using SaludSa.LoggingFunction.Domain.Constantes;
using SaludSa.LoggingFunction.Domain.Ports;
using Azure.Data.Tables;
using System.Text.Json;

namespace SaludSa.LoggingFunction.Application.UseCases;

/// <summary>
/// Caso de uso para procesar eventos de logging.
/// Envía a Application Insights y persiste en Table Storage.
/// </summary>
public class ProcesarLogUseCase : IProcesarLogUseCase
{
    private readonly TelemetryClient _telemetryClient;
    private readonly ITableStoragePort? _tableStorage;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProcesarLogUseCase> _logger;
    private readonly string _tableName;
    private readonly bool _persistLogsInTableStorage;

    /// <summary>
    /// Inicializa el caso de uso de procesamiento de logs.
    /// </summary>
    /// <param name="telemetryClient">Cliente de Application Insights para enviar telemetría.</param>
    /// <param name="tableStorage">Puerto opcional para persistir en Azure Table Storage.</param>
    /// <param name="configuration">Configuración de la aplicación (nombre de tabla, persistencia).</param>
    /// <param name="logger">Logger para errores del caso de uso.</param>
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

        _tableName = _configuration[ConstantesProcesamientoLog.CONFIG_NOMBRE_TABLA] ?? ConstantesProcesamientoLog.NOMBRE_TABLA_POR_DEFECTO;
        _persistLogsInTableStorage = bool.Parse(_configuration[ConstantesProcesamientoLog.CONFIG_PERSISTIR_LOGS_EN_TABLE_STORAGE] ?? ConstantesProcesamientoLog.CONFIG_VALOR_FALSO);
    }

    /// <summary>
    /// Procesa un evento de log: envía a Application Insights y opcionalmente persiste en Table Storage.
    /// </summary>
    /// <param name="logEvento">Evento de log con mensaje, nivel, servicio origen y propiedades.</param>
    /// <returns>Tarea que finaliza cuando el procesamiento termina (las excepciones se registran y no se relanzan).</returns>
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
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, ConstantesProcesamientoLog.MENSAJE_ERROR_PROCESAR_LOG,
                    logEvento.ServicioOrigen, logEvento.CorrelacionId);
            }
        }
    }

    private void TrackToApplicationInsights(LogEvento logEvento)
    {
        var na = ConstantesProcesamientoLog.VALOR_POR_DEFECTO_NO_DISPONIBLE;
        var properties = new Dictionary<string, string>
        {
            { ConstantesProcesamientoLog.COLUMNA_SERVICIO_ORIGEN, logEvento.ServicioOrigen },
            { ConstantesProcesamientoLog.COLUMNA_CORRELACION_ID, logEvento.CorrelacionId },
            { ConstantesProcesamientoLog.COLUMNA_USUARIO, logEvento.Usuario ?? na },
            { ConstantesProcesamientoLog.COLUMNA_IP_CLIENTE, logEvento.IpCliente ?? na }
        };

        if (logEvento.Propiedades != null)
        {
            foreach (var prop in logEvento.Propiedades)
            {
                properties[ConstantesProcesamientoLog.PREFIJO_PROPIEDAD_PERSONALIZADA + prop.Key] = prop.Value;
            }
        }

        switch (logEvento.Nivel.ToUpper())
        {
            case ConstantesProcesamientoLog.NIVEL_INFO:
                _telemetryClient.TrackTrace(logEvento.Mensaje, SeverityLevel.Information, properties);
                break;
            case ConstantesProcesamientoLog.NIVEL_WARNING:
                _telemetryClient.TrackTrace(logEvento.Mensaje, SeverityLevel.Warning, properties);
                break;
            case ConstantesProcesamientoLog.NIVEL_ERROR:
                var exceptionTelemetry = new ExceptionTelemetry(new Exception(logEvento.Mensaje))
                {
                    Message = logEvento.Mensaje,
                    SeverityLevel = SeverityLevel.Error
                };
                exceptionTelemetry.Properties.Add(ConstantesProcesamientoLog.COLUMNA_STACK_TRACE, logEvento.StackTrace ?? na);
                foreach (var prop in properties) 
                    exceptionTelemetry.Properties.Add(prop.Key, prop.Value);
                _telemetryClient.TrackException(exceptionTelemetry);
                break;
            case ConstantesProcesamientoLog.NIVEL_DEBUG:
                _telemetryClient.TrackTrace(logEvento.Mensaje, SeverityLevel.Verbose, properties);
                break;
            default:
                _telemetryClient.TrackTrace(logEvento.Mensaje, SeverityLevel.Information, properties);
                break;
        }
    }

    private async Task PersistToTableStorage(LogEvento logEvento)
    {
        var c = ConstantesProcesamientoLog.VALOR_POR_DEFECTO_NO_DISPONIBLE;
        var entity = new TableEntity(
            partitionKey: $"{logEvento.ServicioOrigen}-{logEvento.FechaEvento:yyyyMM}",
            rowKey: logEvento.CorrelacionId ?? Guid.NewGuid().ToString()
        )
        {
            { ConstantesProcesamientoLog.COLUMNA_TIPO_REGISTRO, ConstantesProcesamientoLog.TIPO_REGISTRO_LOG },
            { ConstantesProcesamientoLog.COLUMNA_TIPO_EVENTO, logEvento.TipoEvento },
            { ConstantesProcesamientoLog.COLUMNA_NIVEL, logEvento.Nivel },
            { ConstantesProcesamientoLog.COLUMNA_MENSAJE, logEvento.Mensaje },
            { ConstantesProcesamientoLog.COLUMNA_SERVICIO_ORIGEN, logEvento.ServicioOrigen },
            { ConstantesProcesamientoLog.COLUMNA_CORRELACION_ID, logEvento.CorrelacionId },
            { ConstantesProcesamientoLog.COLUMNA_FECHA_EVENTO, logEvento.FechaEvento },
            { ConstantesProcesamientoLog.COLUMNA_USUARIO, logEvento.Usuario ?? c },
            { ConstantesProcesamientoLog.COLUMNA_IP_CLIENTE, logEvento.IpCliente ?? c },
            { ConstantesProcesamientoLog.COLUMNA_EXCEPCION, logEvento.Excepcion ?? c },
            { ConstantesProcesamientoLog.COLUMNA_STACK_TRACE, logEvento.StackTrace ?? c }
        };

        if (logEvento.Propiedades != null)
        {
            var propiedadesJson = JsonSerializer.Serialize(logEvento.Propiedades);
            entity.Add(ConstantesProcesamientoLog.COLUMNA_PROPIEDADES, propiedadesJson);
        }

        await _tableStorage!.UpsertEntityAsync(_tableName, entity);
    }

    /// <summary>
    /// Crea una entidad de tabla con las columnas base comunes a todos los eventos de auditoría.
    /// </summary>
    /// <param name="evento">Evento base de auditoría (origen, correlación, usuario, etc.).</param>
    /// <returns>Entidad con PartitionKey, RowKey y columnas base; el llamador debe añadir las columnas específicas del tipo.</returns>
    private static TableEntity CreateAuditoriaBaseEntity(AuditoriaEventoBase evento)
    {
        var rowKey = evento.CorrelacionId ?? Guid.NewGuid().ToString();
        var partitionKey = $"{evento.ServicioOrigen}-{evento.FechaEvento:yyyyMM}";
        var na = ConstantesProcesamientoLog.VALOR_POR_DEFECTO_NO_DISPONIBLE;

        return new TableEntity(partitionKey, rowKey)
        {
            { ConstantesProcesamientoLog.COLUMNA_TIPO_REGISTRO, ConstantesProcesamientoLog.TIPO_REGISTRO_AUDITORIA },
            { ConstantesProcesamientoLog.COLUMNA_TIPO_EVENTO, evento.TipoEvento },
            { ConstantesProcesamientoLog.COLUMNA_SERVICIO_ORIGEN, evento.ServicioOrigen },
            { ConstantesProcesamientoLog.COLUMNA_CORRELACION_ID, evento.CorrelacionId },
            { ConstantesProcesamientoLog.COLUMNA_FECHA_EVENTO, evento.FechaEvento },
            { ConstantesProcesamientoLog.COLUMNA_USUARIO, evento.Usuario ?? na },
            { ConstantesProcesamientoLog.COLUMNA_IP_CLIENTE, evento.IpCliente ?? na },
            { ConstantesProcesamientoLog.COLUMNA_ID_COMPANIA, evento.IdCompania?.ToString() ?? na },
            { ConstantesProcesamientoLog.COLUMNA_PERFIL, evento.Perfil ?? na }
        };
    }

    /// <summary>
    /// Persiste en Table Storage una entidad de auditoría ya construida; no hace nada si el puerto no está configurado.
    /// </summary>
    private async Task PersistAuditoriaEntityAsync(TableEntity entity)
    {
        if (_tableStorage == null)
        {
            return;
        }

        await _tableStorage.UpsertEntityAsync(_tableName, entity);
    }

    /// <summary>
    /// Persiste un evento de auditoría (reporte u otro) en la tabla unificada AuditoriaEventos.
    /// </summary>
    /// <param name="evento">Evento de reporte con servicio origen, usuario, tipo de reporte y detalles.</param>
    /// <returns>Tarea que finaliza cuando la entidad se ha insertado o actualizado; no hace nada si Table Storage no está configurado.</returns>
    public async Task HandleAuditoriaReporteAsync(ReporteEvento evento)
    {
        var na = ConstantesProcesamientoLog.VALOR_POR_DEFECTO_NO_DISPONIBLE;
        var entity = CreateAuditoriaBaseEntity(evento);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_TIPO_REPORTE, evento.TipoReporte ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_SUBREPORTE, evento.Subreporte ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_ACCION, evento.Accion ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_FILTROS_APLICADOS, evento.FiltrosAplicados ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_CANTIDAD_REGISTROS, evento.CantidadRegistros ?? 0);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_RESULTADO_OPERACION, evento.ResultadoOperacion ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_MENSAJE_DETALLE, evento.MensajeDetalle ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_TAMANO_ARCHIVO_BYTES, evento.TamanoArchivoBytes ?? 0L);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_NOMBRE_ARCHIVO, evento.NombreArchivo ?? na);

        await PersistAuditoriaEntityAsync(entity);
    }

    /// <summary>
    /// Persiste un evento de auditoría de cambio crítico (interceptor EF) en la tabla AuditoriaEventos.
    /// </summary>
    /// <param name="evento">Evento de cambio crítico con entidad, acción y valores antes/después.</param>
    /// <returns>Tarea que finaliza cuando la entidad se ha insertado o actualizado; no hace nada si Table Storage no está configurado.</returns>
    public async Task HandleAuditoriaCambioCriticoAsync(CambioCriticoEvento evento)
    {
        var na = ConstantesProcesamientoLog.VALOR_POR_DEFECTO_NO_DISPONIBLE;
        var entity = CreateAuditoriaBaseEntity(evento);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_ENTIDAD, evento.Entidad);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_ID_ENTIDAD, evento.IdEntidad);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_ACCION, evento.Accion);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_VALORES_ANTES, evento.ValoresAntes ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_VALORES_DESPUES, evento.ValoresDespues ?? na);

        await PersistAuditoriaEntityAsync(entity);
    }

    /// <summary>
    /// Persiste un evento de auditoría de consumo de API externa en la tabla AuditoriaEventos.
    /// </summary>
    /// <param name="evento">Evento con nombre de API, URL, método, payloads, código HTTP y tiempos.</param>
    /// <returns>Tarea que finaliza cuando la entidad se ha insertado o actualizado; no hace nada si Table Storage no está configurado.</returns>
    public async Task HandleAuditoriaApiExternaAsync(ApiExternaEvento evento)
    {
        var na = ConstantesProcesamientoLog.VALOR_POR_DEFECTO_NO_DISPONIBLE;
        var tiempoMs = (long)(evento.FechaHoraResponse - evento.FechaHoraRequest).TotalMilliseconds;
        var entity = CreateAuditoriaBaseEntity(evento);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_NOMBRE_API_EXTERNA, evento.NombreApiExterna);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_URL_REQUEST, evento.UrlRequest);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_METODO_HTTP, evento.MetodoHttp);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_PAYLOAD_REQUEST, evento.PayloadRequest ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_PAYLOAD_RESPONSE, evento.PayloadResponse ?? na);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_RESULTADO_HTTP, evento.ResultadoHttp);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_FECHA_HORA_REQUEST, evento.FechaHoraRequest);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_FECHA_HORA_RESPONSE, evento.FechaHoraResponse);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_EXITO, evento.Exito);
        entity.Add(ConstantesProcesamientoLog.COLUMNA_TIEMPO_RESPUESTA_MS, tiempoMs);

        await PersistAuditoriaEntityAsync(entity);
    }
}

