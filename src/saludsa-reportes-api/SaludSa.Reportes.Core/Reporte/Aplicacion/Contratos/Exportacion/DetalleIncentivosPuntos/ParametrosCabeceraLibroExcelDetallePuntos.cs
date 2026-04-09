using System.Text.Json;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Datos de solicitud y cabecera para armar el libro Excel de detalle de incentivos por puntos.
/// </summary>
/// <param name="Request">Solicitud de exportación del reporte (título, filtros, sponsor).</param>
/// <param name="Filtros">Filtros en JSON (fechas y demás criterios).</param>
/// <param name="SolicitudListado">Solicitud gRPC al servicio de Ventas para el listado.</param>
/// <param name="SponsorId">Identificador del sponsor para cabecera, si aplica.</param>
public sealed record ParametrosCabeceraLibroExcelDetallePuntos(
    ExportarReporteRequest Request,
    JsonElement Filtros,
    ConsultarResumenIncentivosPuntosExportacionSolicitud SolicitudListado,
    string? SponsorId);
