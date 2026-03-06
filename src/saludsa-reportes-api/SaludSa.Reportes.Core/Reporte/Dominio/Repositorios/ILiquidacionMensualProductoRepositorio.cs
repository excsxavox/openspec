using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para el Reporte de Liquidación Mensual por Producto (sl_rp_liquidacion_mensual_producto).
/// </summary>
public interface ILiquidacionMensualProductoRepositorio
{
    /// <summary>
    /// Consulta liquidación mensual por producto con paginación para el período año-mes indicado.
    /// </summary>
    /// <param name="request">Criterios (FechaAnioMes en formato yyyy-MM)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros</returns>
    Task<(List<ReporteLiquidacionMensualProductoItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionMensualProductoAsync(
        ReporteLiquidacionMensualProductoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los registros para exportación (sin paginación).
    /// </summary>
    Task<List<ReporteLiquidacionMensualProductoItemDto>> ConsultarLiquidacionMensualProductoParaExportarAsync(
        ReporteLiquidacionMensualProductoExportarRequest request,
        CancellationToken cancellationToken = default);
}
