using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Contrato para publicar eventos de carga masiva a Service Bus.
/// </summary>
public interface IBulkLoadServiceBusService
{
    /// <summary>
    /// Envía un job a la cola para procesamiento.
    /// </summary>
    Task EnviarJobParaProcesarAsync(string jobId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Publica un evento de progreso al Topic.
    /// </summary>
    Task PublicarEventoProgresoAsync(
        PublicarEventoProgresoRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Publica un evento de fallo al Topic.
    /// </summary>
    Task PublicarEventoFallidoAsync(
        string jobId,
        string mensajeError,
        List<ErrorValidacionDto>? errores = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Publica un evento de completado al Topic.
    /// </summary>
    Task PublicarEventoCompletadoAsync(
        string jobId,
        int totalFilas,
        int filasExitosas,
        int filasConErrores,
        CancellationToken cancellationToken = default);
}
