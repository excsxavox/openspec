namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Valores por defecto para parametrización de incentivos por puntos (mapas IdPlan → puntos).
/// </summary>
public static class IncentivosPuntosParametrizacionConstantes
{
    /// <summary>
    /// Si el cliente no envía <c>CodigoIncentivoParametros</c>, se usan los mismos parámetros que incentivos por agencia
    /// (presupuesto por plan y upgrade), alineado al plan técnico de puntos en Ventas.
    /// </summary>
    public const string CodigoIncentivoParametrosPorDefecto = "ResumenIncentivoPuntos";

    /// <summary>Tipo de fila en <c>IncentivoParametros</c> para metas de comisión por puntos (vendedor).</summary>
    public const string TipoParametroIncentivoMeta = "META";

    /// <summary>Valor de <c>TipoParametro</c> en filas META: umbrales de puntos (tramos).</summary>
    public const string TipoParametroMetaCantidad = "CANTIDAD";

    /// <summary>Valor de <c>TipoParametro</c> en filas META: comisión monetaria por tramo.</summary>
    public const string TipoParametroMetaValorMonetario = "VALOR_MONETARIO";

    /// <summary>Clave en el objeto <c>parametros</c> del body hacia el motor: lista de umbrales.</summary>
    public const string ClaveParametrosMotorCantidad = "cantidad";

    /// <summary>Clave en el objeto <c>parametros</c> del body hacia el motor: lista de comisiones por tramo.</summary>
    public const string ClaveParametrosMotorValorMonetario = "valorMonetario";

    /// <summary>Clave en <c>parametrosRegla</c> con el total de puntos del vendedor en el período.</summary>
    public const string ClaveParametroReglaTotalPuntos = "totalPuntos";
}
