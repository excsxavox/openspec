using Reportes.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para exportar en un único Excel el detalle de liquidación de facturación (cabecera estándar como ventas y cuerpo con resumen, desglose y distribución).
/// </summary>
public interface IExportarFacturacionDetalleLiquidacionServicio
{
    /// <summary>
    /// Genera el libro Excel consolidado a partir de los filtros en <paramref name="request"/>.<c>Filtros</c>.
    /// Las consultas de datos y la carga opcional de sponsor se ejecutan en paralelo en la implementación.
    /// </summary>
    /// <param name="request">Request de exportación; <c>filtros</c> debe incluir <c>fechaHasta</c> y opcionalmente <c>reportePorProducto</c>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes del archivo y total de filas de datos consideradas en la exportación.</returns>
    Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default);
}
