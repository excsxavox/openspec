using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;

namespace SaludSa.LoggingFunction.Application.Ports;

/// <summary>
/// Puerto de entrada que expone las operaciones de procesamiento de logs y auditoría.
/// Usado por las estrategias de eventos para delegar la persistencia y telemetría.
/// </summary>
public interface IProcesarLogUseCase
{
    /// <summary>
    /// Procesa un evento de log operacional (Application Insights y opcionalmente Table Storage).
    /// </summary>
    Task HandleAsync(LogEvento logEvento);

    /// <summary>
    /// Persiste un evento de auditoría de reporte en Table Storage.
    /// </summary>
    Task HandleAuditoriaReporteAsync(ReporteEvento evento);

    /// <summary>
    /// Persiste un evento de auditoría de cambio crítico en Table Storage.
    /// </summary>
    Task HandleAuditoriaCambioCriticoAsync(CambioCriticoEvento evento);

    /// <summary>
    /// Persiste un evento de auditoría de API externa en Table Storage.
    /// </summary>
    Task HandleAuditoriaApiExternaAsync(ApiExternaEvento evento);
}
