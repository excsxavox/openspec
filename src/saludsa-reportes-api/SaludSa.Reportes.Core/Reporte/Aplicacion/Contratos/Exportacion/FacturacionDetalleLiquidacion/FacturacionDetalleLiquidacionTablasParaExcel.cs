using Reportes.Aplicacion.DTOs;

namespace Reportes.Aplicacion.Contratos;

/// <summary>Listas de datos de los distintos reportes de facturación agregadas para el informe de detalle de liquidación (exportación).</summary>
public sealed record FacturacionDetalleLiquidacionTablasParaExcel(
    List<LiquidacionTotalesCabeceraItemDto> TotalesCabecera,
    List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> PrimerPago,
    List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> SegundoPago,
    List<LiquidacionCobrosNoRealizadosDesgloceItemDto> CobrosNoRealizados,
    List<LiquidacionCabeceraSubDetalleDiarioItemDto> SubDetalleDiario,
    List<TarifaPlanProductoComponentesPrimasItemDto> ComponentesPrimas);
