using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para el Reporte de Liquidación Pagos Mensuales Segundo Pago Desglose (sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose).
/// </summary>
public interface ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio
{
    /// <summary>
    /// Consulta con filtros y paginación (datos agregados por empresa, producto, grupo, plan, plan detalle, mes, año, mes letras; PRIMER_PAGO = 0).
    /// </summary>
    Task<(List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> Datos, int TotalRegistros)> ConsultarPagosMensualesSegundoPagoDesgloseAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los registros agregados para exportación (sin paginación).
    /// </summary>
    Task<List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto>> ConsultarPagosMensualesSegundoPagoDesgloseParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default);
}
