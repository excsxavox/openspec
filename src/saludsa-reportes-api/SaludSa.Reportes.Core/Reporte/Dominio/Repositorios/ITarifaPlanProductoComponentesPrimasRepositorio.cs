using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida del reporte de componentes de tarifa y primas (sl_rp_tarifas_plan_producto + lakehouse ASB + pagos cuota).
/// Filtros por rango de <c>CMP_FECHA_PAGADA</c> (medio abierto), listas opcionales de planes y sponsors; productos y grupo producto no aplican al join actual.
/// </summary>
public interface ITarifaPlanProductoComponentesPrimasRepositorio
{
    /// <summary>
    /// Ejecuta el query agregado con paginación en memoria sobre el resultado completo.
    /// </summary>
    Task<(List<TarifaPlanProductoComponentesPrimasItemDto> Datos, int TotalRegistros)> ConsultarAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta el query agregado sin paginación (exportación lógica).
    /// </summary>
    Task<List<TarifaPlanProductoComponentesPrimasItemDto>> ConsultarParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default);
}
