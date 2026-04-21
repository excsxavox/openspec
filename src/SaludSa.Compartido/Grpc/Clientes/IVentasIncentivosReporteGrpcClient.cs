using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Cliente gRPC para consultar el resumen de incentivos (exportación) desde Ventas API.
/// </summary>
public interface IVentasIncentivosReporteGrpcClient
{
    /// <summary>
    /// Obtiene en Ventas los datos para exportar el Excel de incentivos por agencia (flujo ejecutivo).
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON igual que <c>POST .../incentivos-por-agencia/consultar</c> en Ventas.</param>
    /// <param name="encabezadosOpcionales">Metadatos (p. ej. Authorization).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task<ObtenerDatosExportacionIncentivosPorAgenciaRespuesta> ObtenerDatosExportacionIncentivosPorAgenciaFlujoEjecutivoAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene en Ventas los datos para exportar el Excel del resumen de incentivos por ventas (sin paginación).
    /// En el servidor Ventas se ejecuta el mismo orquestador por periodo que el HTTP (1, 3 o 12 meses); el nombre del RPC conserva «Mensual» por compatibilidad del contrato gRPC.
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON igual que <c>POST .../resumen-incentivos-ventas/consultar</c> en Ventas.</param>
    /// <param name="perfiles">Perfiles Nexsa y códigos de rol (misma semántica que el body HTTP de exportación).</param>
    /// <param name="encabezadosOpcionales">Metadatos (p. ej. Authorization).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task<ConsultarResumenIncentivosVentasMensualExportacionRespuesta> ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
        string solicitudConsultaJson,
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene en Ventas los datos para exportar el Excel de incentivo mis ventas (sin paginación ni detalle por celda).
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON igual que <c>POST /api/ventas/v1/incentivo-mis-ventas/consultar</c> en Ventas.</param>
    /// <param name="encabezadosOpcionales">Metadatos (p. ej. Authorization).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task<ConsultarIncentivoMisVentasParaExportacionRespuesta> ConsultarIncentivoMisVentasParaExportacionAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene en Ventas los datos para un solo Excel de exportación: respuesta de <c>incentivos-por-puntos/consultar</c> (sin paginación) y de <c>consultar-total</c>.
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON igual que <c>POST /api/ventas/v1/incentivos-por-puntos/consultar</c> en Ventas.</param>
    /// <param name="encabezadosOpcionales">Metadatos (p. ej. Authorization).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task<ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalRespuesta> ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene en Ventas los datos para un solo Excel de exportación: respuesta de <c>incentivos-por-ventas/consultar</c> (sin paginación) y de <c>consultar-total</c>.
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON igual que <c>POST /api/ventas/v1/incentivos-por-ventas/consultar</c> en Ventas.</param>
    /// <param name="encabezadosOpcionales">Metadatos (p. ej. Authorization).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task<ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalRespuesta> ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);
}
