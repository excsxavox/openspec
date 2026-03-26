using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para el Reporte de Liquidación Pagos Mensuales Primer Pago Desglose (sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose).
/// </summary>
public interface ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio
{
    /// <summary>
    /// Consulta con filtros y paginación (datos agregados por empresa, producto, grupo, plan, plan detalle, mes, año, mes letras).
    /// </summary>
    Task<(List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> Datos, int TotalRegistros)> ConsultarPagosMensualesPrimerPagoDesgloseAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los registros agregados para exportación (sin paginación).
    /// </summary>
    Task<List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>> ConsultarPagosMensualesPrimerPagoDesgloseParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default);
}
