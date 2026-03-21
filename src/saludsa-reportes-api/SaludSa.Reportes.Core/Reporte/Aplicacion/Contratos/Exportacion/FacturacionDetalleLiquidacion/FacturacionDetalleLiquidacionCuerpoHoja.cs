namespace Reportes.Aplicacion.Contratos;

/// <summary>Tablas de datos y rango de fechas en texto para el cuerpo del informe de detalle de liquidación (exportación).</summary>
public sealed record FacturacionDetalleLiquidacionCuerpoHoja(
    FacturacionDetalleLiquidacionTablasParaExcel Tablas,
    string? FechaDesdeTexto,
    string FechaHastaTexto);
