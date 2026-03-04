using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para el Reporte de Liquidación Resumen (sl_rp_liquidacion_cabecera_resumen + pagos mensuales + totales devoluciones).
/// </summary>
public interface ILiquidacionResumenRepositorio
{
    /// <summary>
    /// Consulta liquidación resumen con paginación para el período año-mes indicado.
    /// </summary>
    /// <param name="request">Criterios (FechaAnioMes en formato yyyy-MM)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros</returns>
    Task<(List<ReporteLiquidacionResumenItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionResumenAsync(
        ReporteLiquidacionResumenConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los registros de liquidación resumen para exportación (sin paginación).
    /// </summary>
    Task<List<ReporteLiquidacionResumenItemDto>> ConsultarLiquidacionResumenParaExportarAsync(
        ReporteLiquidacionResumenExportarRequest request,
        CancellationToken cancellationToken = default);
}
