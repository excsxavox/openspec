namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Payload devuelto por Ventas (gRPC) para exportar Excel con hojas <c>consultar</c> y <c>consultar-total</c>.
/// </summary>
/// <param name="DatosConsultarJson">JSON de la tabla consultar.</param>
/// <param name="DatosTotalJson">JSON de consultar-total.</param>
/// <param name="FiltrosJson">JSON de filtros aplicados.</param>
/// <param name="FechaDesdeIso">Fecha desde en ISO (opcional).</param>
/// <param name="FechaHastaIso">Fecha hasta en ISO (opcional).</param>
/// <param name="SponsorId">Identificador de sponsor (opcional).</param>
public readonly record struct ExportacionIncentivosConsultaYTotalBundle(
    string DatosConsultarJson,
    string DatosTotalJson,
    string FiltrosJson,
    string? FechaDesdeIso,
    string? FechaHastaIso,
    string? SponsorId);

/// <summary>
/// Prefijo de nombre de archivo y mensaje de log de error para la exportación Excel consulta + total.
/// </summary>
/// <param name="PrefijoNombreArchivoSinExtension">Prefijo del nombre del archivo generado.</param>
/// <param name="MensajeErrorOperacionLog">Mensaje al registrar errores de operación en el log.</param>
public readonly record struct ExportacionExcelConsultaYTotalOpciones(
    string PrefijoNombreArchivoSinExtension,
    string MensajeErrorOperacionLog);
