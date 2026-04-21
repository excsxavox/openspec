namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Códigos estables de líneas «cobros por agrupación» en <c>incentivo-mis-ventas</c> (modal de detalle y grilla).
/// </summary>
public static class IncentivosMisVentasCobrosAgrupacionCodigosConstantes
{
    /// <summary>Prefijo de <see cref="IncentivosMisVentasCobrosAgrupacionLineaCalculoDto.Codigo"/>.</summary>
    public const string PrefijoCodigoLineaCobrosAgrupacion = "COBROS_AGRUP_";

    /// <summary>Sufijo para puntos cobrados en el mes de la venta.</summary>
    public const string SufijoCodigoLineaMesActual = "_MES_ACTUAL";

    /// <summary>Sufijo para puntos por cobros de ventas de meses anteriores.</summary>
    public const string SufijoCodigoLineaMesesAnteriores = "_MESES_ANTERIORES";
}
