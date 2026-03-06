using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para el Reporte de Liquidación Distribución de Primas (sl_rp_liquidacion_distribucion_primas).
/// </summary>
public interface ILiquidacionDistribucionPrimasRepositorio
{
    /// <summary>
    /// Consulta liquidación distribución de primas con paginación para el período año-mes indicado.
    /// </summary>
    Task<(List<ReporteLiquidacionDistribucionPrimasItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionDistribucionPrimasAsync(
        ReporteLiquidacionDistribucionPrimasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los registros para exportación (sin paginación).
    /// </summary>
    Task<List<ReporteLiquidacionDistribucionPrimasItemDto>> ConsultarLiquidacionDistribucionPrimasParaExportarAsync(
        ReporteLiquidacionDistribucionPrimasExportarRequest request,
        CancellationToken cancellationToken = default);
}
