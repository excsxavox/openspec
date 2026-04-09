using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Stub cuando no está configurada <c>gRPC:VentasUrl</c>. La exportación internacional por puntos fallará con mensaje claro.
/// </summary>
public sealed class VentasIncentivosPuntosGrpcClientStub : IVentasIncentivosPuntosGrpcClient
{
    private const string Mensaje =
        "Cliente gRPC de Ventas (incentivos por puntos) no configurado. Defina gRPC:VentasUrl en appsettings (URL base del API de Ventas, HTTP/2).";

    /// <inheritdoc />
    public Task<IncentivosPuntosExportacionRespuesta> ConsultarResumenPorMesParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(Mensaje);

    /// <inheritdoc />
    public Task<IncentivosPuntosExportacionRespuesta> ConsultarDetalleListadoParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(Mensaje);

    /// <inheritdoc />
    public Task<IncentivosPuntosExportacionRespuesta> ConsultarDetallePorPersonaParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(Mensaje);
}
