using System.Text.Json;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Datos de solicitud y cabecera para armar el libro Excel de detalle internacional.
/// </summary>
/// <param name="Request">Solicitud de exportación del reporte (título, filtros, sponsor).</param>
/// <param name="Filtros">Filtros en JSON (fechas y demás criterios).</param>
/// <param name="SolicitudListado">Solicitud gRPC al servicio de Ventas para el listado.</param>
/// <param name="SponsorId">Identificador del sponsor para cabecera, si aplica.</param>
public sealed record ParametrosCabeceraLibroExcelDetalleInternacional(
    ExportarReporteRequest Request,
    JsonElement Filtros,
    ConsultarResumenInternacionalExportacionSolicitud SolicitudListado,
    string? SponsorId);
