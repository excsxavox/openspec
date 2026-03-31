using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación vacía de <see cref="IBulkLoadServiceBusService"/> para entornos locales sin <c>ServiceBus:ConnectionString</c>.
/// </summary>
public sealed class BulkLoadServiceBusServiceNoOp : IBulkLoadServiceBusService
{
    /// <inheritdoc />
    public Task EnviarJobParaProcesarAsync(string jobId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    /// <inheritdoc />
    public Task PublicarEventoProgresoAsync(
        PublicarEventoProgresoRequest request,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    /// <inheritdoc />
    public Task PublicarEventoFallidoAsync(
        string jobId,
        string mensajeError,
        List<ErrorValidacionDto>? errores = null,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    /// <inheritdoc />
    public Task PublicarEventoCompletadoAsync(
        string jobId,
        int totalFilas,
        int filasExitosas,
        int filasConErrores,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
