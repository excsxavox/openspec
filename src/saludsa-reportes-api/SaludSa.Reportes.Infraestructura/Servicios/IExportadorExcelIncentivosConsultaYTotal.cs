namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Contrato común de los servicios que arman el Excel «consultar + consultar-total» desde JSON de Ventas.
/// </summary>
public interface IExportadorExcelIncentivosConsultaYTotal
{
    /// <summary>
    /// Genera el archivo Excel a partir de los JSON de consulta y totales.
    /// </summary>
    /// <param name="datosConsultarJson">JSON de la respuesta <c>consultar</c>.</param>
    /// <param name="datosTotalJson">JSON de la respuesta <c>consultar-total</c>.</param>
    /// <param name="filtrosJson">JSON de filtros para el encabezado del reporte.</param>
    /// <param name="fechaDesde">Fecha desde (cabecera ejecutiva).</param>
    /// <param name="fechaHasta">Fecha hasta (cabecera ejecutiva).</param>
    /// <param name="sponsorId">Identificador de sponsor para datos del sponsor (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Contenido binario del libro Excel.</returns>
    Task<byte[]> ExportarAsync(
        string datosConsultarJson,
        string datosTotalJson,
        string filtrosJson,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? sponsorId,
        CancellationToken cancellationToken = default);
}
