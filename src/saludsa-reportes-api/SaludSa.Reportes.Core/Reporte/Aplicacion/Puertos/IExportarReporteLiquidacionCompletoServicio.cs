using Reportes.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para exportar en un único documento Excel los tres reportes de liquidación:
/// Resumen, Mensual Producto y Distribución de Primas.
/// </summary>
public interface IExportarReporteLiquidacionCompletoServicio
{
    /// <summary>
    /// Genera un único archivo Excel con tres hojas (una por cada reporte de liquidación) para el período indicado.
    /// </summary>
    /// <param name="request">Request con filtros.fechaAnioMes (yyyy-MM) y nombreArchivo (.xlsx).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes del archivo y total de registros exportados (suma de las tres hojas).</returns>
    Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default);
}
