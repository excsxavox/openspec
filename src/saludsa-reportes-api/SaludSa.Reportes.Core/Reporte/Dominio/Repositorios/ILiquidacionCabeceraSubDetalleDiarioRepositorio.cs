using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio del reporte sl_rp_liquidacion_cabecera_sub_detalle_diario (agrupación por empresa, producto, plan, fecha año; vigencia en rango).
/// </summary>
public interface ILiquidacionCabeceraSubDetalleDiarioRepositorio
{
    /// <summary>
    /// Consulta paginada sobre el resultado agregado en memoria.
    /// </summary>
    Task<(List<LiquidacionCabeceraSubDetalleDiarioItemDto> Datos, int TotalRegistros)> ConsultarCabeceraSubDetalleDiarioAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta completa para exportación.
    /// </summary>
    Task<List<LiquidacionCabeceraSubDetalleDiarioItemDto>> ConsultarCabeceraSubDetalleDiarioParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default);
}
