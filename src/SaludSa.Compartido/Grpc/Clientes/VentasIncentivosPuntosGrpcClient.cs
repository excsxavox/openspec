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
    public async Task<IncentivosPuntosExportacionRespuesta> ConsultarResumenPorMesParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximo);
            var respuesta = await _cliente.ConsultarResumenPorMesParaExportacionAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
            return respuesta;
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al consultar resumen incentivos por puntos para exportación", ex);
            throw new ErrorOperacionException("Error al consultar resumen de incentivos por puntos en Ventas (gRPC).", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IncentivosPuntosExportacionRespuesta> ConsultarDetalleListadoParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximo);
            return await _cliente.ConsultarDetalleListadoParaExportacionAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al consultar detalle listado incentivos por puntos para exportación", ex);
            throw new ErrorOperacionException("Error al consultar detalle listado de incentivos por puntos en Ventas (gRPC).", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IncentivosPuntosExportacionRespuesta> ConsultarDetallePorPersonaParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximo);
            return await _cliente.ConsultarDetallePorPersonaParaExportacionAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al consultar detalle por persona incentivos por puntos para exportación", ex);
            throw new ErrorOperacionException("Error al consultar detalle por persona de incentivos por puntos en Ventas (gRPC).", ex);
        }
    }
}
