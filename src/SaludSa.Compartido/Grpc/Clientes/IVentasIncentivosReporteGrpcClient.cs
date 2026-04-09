using Grpc.Core;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Cliente gRPC para consultar el resumen de incentivos (exportación) desde Ventas API.
/// </summary>
public interface IVentasIncentivosReporteGrpcClient
{
    /// <summary>
    /// Obtiene el JSON de filas (misma forma que el HTTP) sin paginación.
    /// </summary>
    /// <param name="solicitud">Parámetros de consulta.</param>
    /// <param name="encabezadosOpcionales">Metadatos (p. ej. Authorization).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con <see cref="ConsultarResumenIncentivosPuntosExportacionRespuesta.DatosJson"/>.</returns>
    Task<ConsultarResumenIncentivosPuntosExportacionRespuesta> ConsultarResumenIncentivosPuntosParaExportacionAsync(
        ConsultarResumenIncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);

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
    /// <param name="encabezadosOpcionales">Metadatos (p. ej. Authorization).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task<ConsultarResumenIncentivosVentasMensualExportacionRespuesta> ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);
}
