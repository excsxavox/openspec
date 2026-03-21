using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para el Reporte de Liquidación Cobros No Realizados Desglose (sl_rp_liquidacion_cobros_no_realizados_desgloce).
/// Periodo = mes indicado con fin = min(último día del mes, fecha actual). Agregación por ID (mes vigencia) y FECHA (MES_LETRAS), orden por ID.
/// </summary>
public interface ILiquidacionCobrosNoRealizadosDesgloceRepositorio
{
    /// <summary>
    /// Consulta con filtros y paginación: CMP_FECHA_A_PAGAR en periodo, CMP_FECHA_PAGADA no cobrado en periodo, <c>GROUP BY ID, FECHA</c>, <c>COUNT(ID_CLIENTE_PLAN_PRODUCTO)</c>.
    /// </summary>
    Task<(List<LiquidacionCobrosNoRealizadosDesgloceItemDto> Datos, int TotalRegistros)> ConsultarCobrosNoRealizadosDesgloceAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los registros para exportación (sin paginación).
    /// </summary>
    Task<List<LiquidacionCobrosNoRealizadosDesgloceItemDto>> ConsultarCobrosNoRealizadosDesgloceParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default);
}
