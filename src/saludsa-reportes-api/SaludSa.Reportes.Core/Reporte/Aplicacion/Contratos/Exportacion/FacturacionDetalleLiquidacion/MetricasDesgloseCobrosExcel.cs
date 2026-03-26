namespace Reportes.Aplicacion.Contratos;

/// <summary>Métricas y fechas del bloque desglose de cobros en el informe de detalle de liquidación (exportación).</summary>
public readonly record struct MetricasDesgloseCobrosExcel(
    string? FechaDesdeTexto,
    string FechaHastaTexto,
    int PlanesVendidos,
    int CobrosPrimera,
    int CobrosSegunda,
    int CobrosRealizados,
    int NoRealizados);
