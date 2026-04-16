using Grpc.Core;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Cliente gRPC hacia Ventas para consultas de incentivos por puntos (exportación Reportes; misma carga que las APIs HTTP).
/// </summary>
public interface IVentasIncentivosPuntosGrpcClient
{
    /// <summary>
    /// Equivalente a <c>POST .../incentivos-puntos/resumen-por-mes/consultar</c> sin paginación.
    /// </summary>
    Task<IncentivosPuntosExportacionRespuesta> ConsultarResumenPorMesParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Equivalente a <c>POST .../incentivos-puntos/detalle/consultar</c> sin paginación.
    /// </summary>
    Task<IncentivosPuntosExportacionRespuesta> ConsultarDetalleListadoParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Equivalente a <c>POST .../incentivos-puntos/detalle-por-persona/consultar</c> sin paginación.
    /// </summary>
    Task<IncentivosPuntosExportacionRespuesta> ConsultarDetallePorPersonaParaExportacionAsync(
        IncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);
}
