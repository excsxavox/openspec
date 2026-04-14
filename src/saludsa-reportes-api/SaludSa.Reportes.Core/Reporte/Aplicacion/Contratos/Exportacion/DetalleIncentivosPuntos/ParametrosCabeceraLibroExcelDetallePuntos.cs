using System.Text.Json;

namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Datos de solicitud y cabecera para armar el libro Excel de detalle de incentivos por puntos.
/// </summary>
/// <param name="Request">Solicitud de exportación del reporte (título, filtros, sponsor).</param>
/// <param name="Filtros">Filtros en JSON (fechas y demás criterios).</param>
/// <param name="SolicitudListado">Filtros de listado alineados con la consulta de incentivos por puntos en Ventas.</param>
/// <param name="SponsorId">Identificador del sponsor para cabecera, si aplica.</param>
public sealed record ParametrosCabeceraLibroExcelDetallePuntos(
    ExportarReporteRequest Request,
    JsonElement Filtros,
    IncentivosPuntosExportacionCabeceraSolicitud SolicitudListado,
    string? SponsorId);
