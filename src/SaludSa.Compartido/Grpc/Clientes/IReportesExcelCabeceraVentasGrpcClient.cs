using Grpc.Core;
using SaludSa.Compartido.Grpc.ReportesExcelCabeceraVentas;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Cliente del servicio gRPC de Reportes que genera plantillas Excel con cabecera corporativa para completar desde Ventas.
/// </summary>
public interface IReportesExcelCabeceraVentasGrpcClient
{
    /// <summary>
    /// Solicita un libro con las cabeceras indicadas (misma URL base que Descargas de Reportes).
    /// </summary>
    /// <param name="solicitud">Definición de hojas, fechas, sponsor y filtros verticales.</param>
    /// <param name="encabezadosOpcionales">Metadatos gRPC (p. ej. Authorization).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes del libro y posición de inicio del cuerpo por hoja.</returns>
    Task<GenerarLibroCabecerasRespuesta> GenerarLibroConCabecerasAsync(
        GenerarLibroCabecerasSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default);
}
