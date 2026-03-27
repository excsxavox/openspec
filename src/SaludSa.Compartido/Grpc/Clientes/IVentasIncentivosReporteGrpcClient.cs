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
    /// <returns>Respuesta con <see cref="ConsultarResumenInternacionalExportacionRespuesta.DatosJson"/>.</returns>
    Task<ConsultarResumenInternacionalExportacionRespuesta> ConsultarResumenInternacionalParaExportacionAsync(
        ConsultarResumenInternacionalExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);
}
