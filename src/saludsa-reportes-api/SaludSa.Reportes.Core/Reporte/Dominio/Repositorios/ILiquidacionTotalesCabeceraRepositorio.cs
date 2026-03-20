using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para el Reporte de Liquidación Totales Cabecera (sl_rp_liquidacion_totales_cabecera).
/// </summary>
public interface ILiquidacionTotalesCabeceraRepositorio
{
    /// <summary>
    /// Consulta liquidación totales cabecera con filtros y paginación (datos agregados por sponsor, producto, grupo producto, plan).
    /// </summary>
    /// <param name="request">Criterios (FechaHasta, FechaDesde, Productos, Planes, Sponsors, GrupoProducto)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems agregados y total de grupos</returns>
    Task<(List<LiquidacionTotalesCabeceraItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionTotalesCabeceraAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los registros agregados para exportación (sin paginación).
    /// </summary>
    Task<List<LiquidacionTotalesCabeceraItemDto>> ConsultarLiquidacionTotalesCabeceraParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default);
}
