using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;
using SaludSa.Compartido.Logging.Abstractions;
using ClienteVentasIncentivosPuntos = global::SaludSa.Compartido.Grpc.VentasIncentivosPuntos.VentasIncentivosPuntos.VentasIncentivosPuntosClient;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC de incentivos por puntos para exportación.
/// </summary>
public sealed class VentasIncentivosPuntosGrpcClient : IVentasIncentivosPuntosGrpcClient
{
    private static readonly TimeSpan PlazoMaximo = TimeSpan.FromMinutes(3);

    private readonly ClienteVentasIncentivosPuntos _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el cliente.
    /// </summary>
    public VentasIncentivosPuntosGrpcClient(
        ClienteVentasIncentivosPuntos cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public Task<IncentivosPuntosExportacionRespuesta> ConsultarResumenPorMesParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        EjecutarRpcAsync(
            "Error al consultar resumen de incentivos por puntos en Ventas (gRPC).",
            "Error gRPC al consultar resumen incentivos por puntos para exportación",
            (deadline, ct) => _cliente.ConsultarResumenPorMesParaExportacionAsync(
                    solicitud,
                    encabezadosOpcionales,
                    deadline: deadline,
                    ct)
                .ResponseAsync,
            cancellationToken);

    /// <inheritdoc />
    public Task<IncentivosPuntosExportacionRespuesta> ConsultarDetalleListadoParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        EjecutarRpcAsync(
            "Error al consultar detalle listado de incentivos por puntos en Ventas (gRPC).",
            "Error gRPC al consultar detalle listado incentivos por puntos para exportación",
            (deadline, ct) => _cliente.ConsultarDetalleListadoParaExportacionAsync(
                    solicitud,
                    encabezadosOpcionales,
                    deadline: deadline,
                    ct)
                .ResponseAsync,
            cancellationToken);

    /// <inheritdoc />
    public Task<IncentivosPuntosExportacionRespuesta> ConsultarDetallePorPersonaParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        EjecutarRpcAsync(
            "Error al consultar detalle por persona de incentivos por puntos en Ventas (gRPC).",
            "Error gRPC al consultar detalle por persona incentivos por puntos para exportación",
            (deadline, ct) => _cliente.ConsultarDetallePorPersonaParaExportacionAsync(
                    solicitud,
                    encabezadosOpcionales,
                    deadline: deadline,
                    ct)
                .ResponseAsync,
            cancellationToken);

    private async Task<IncentivosPuntosExportacionRespuesta> EjecutarRpcAsync(
        string mensajeErrorOperacion,
        string mensajeLogError,
        Func<DateTime, CancellationToken, Task<IncentivosPuntosExportacionRespuesta>> invocar,
        CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow.Add(PlazoMaximo);
        try
        {
            return await invocar(deadline, cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(mensajeLogError, ex);
            throw new ErrorOperacionException(mensajeErrorOperacion, ex);
        }
    }
}
