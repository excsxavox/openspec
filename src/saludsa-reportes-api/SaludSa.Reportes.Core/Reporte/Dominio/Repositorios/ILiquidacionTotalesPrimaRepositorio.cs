using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para el reporte de liquidación totales prima (<c>sl_rp_liquidacion_totales_prima</c>), agregado con LINQ.
/// </summary>
public interface ILiquidacionTotalesPrimaRepositorio
{
    /// <summary>
    /// Consulta con filtros y paginación (agrupación alineada al query de negocio).
    /// </summary>
    /// <param name="request">Criterios (fechas, productos, planes, sponsors, grupo producto).</param>
    /// <param name="pagina">Página (base 1).</param>
    /// <param name="tamanoPagina">Tamaño de página.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Ítems agregados y total de grupos.</returns>
    Task<(List<LiquidacionTotalesPrimaItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionTotalesPrimaAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta completa para exportación (sin paginación).
    /// </summary>
    Task<List<LiquidacionTotalesPrimaItemDto>> ConsultarLiquidacionTotalesPrimaParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default);
}
