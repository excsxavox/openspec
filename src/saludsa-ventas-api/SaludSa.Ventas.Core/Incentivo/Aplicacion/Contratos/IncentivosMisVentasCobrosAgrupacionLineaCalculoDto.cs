namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Una fila de cobros por agrupación (puntos) antes del mapeo a contrato HTTP de <c>incentivo-mis-ventas</c>.
/// </summary>
public sealed class IncentivosMisVentasCobrosAgrupacionLineaCalculoDto
{
    /// <summary>Código estable (p. ej. <c>COBROS_AGRUP_…_MES_ACTUAL</c>).</summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Texto «CONCEPTO DE CÁLCULO».</summary>
    public string ConceptoCalculo { get; set; } = string.Empty;

    /// <summary>Un valor por cada mes de <see cref="FilaTablaIncentivosPorAgenciaDto"/> mensual en orden cronológico (excluye TOTALES).</summary>
    public List<decimal> ValoresPorMes { get; set; } = new();

    /// <summary>
    /// Cantidad de ventas que aportan al detalle por mes (misma longitud y orden que <see cref="ValoresPorMes"/>);
    /// para «mes actual» cuenta filas con <c>PuntosCobrados</c> ≠ 0; para «meses anteriores» con <c>PuntosCobradosMesesAnteriores</c> ≠ 0.
    /// </summary>
    public List<int> CantidadRegistrosDetallePorMes { get; set; } = new();
}
