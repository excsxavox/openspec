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

    /// <summary>Tipo de fila en <c>IncentivoParametros</c> para puntos: <c>RelacionId</c> lista ids (plan o grupo) según <c>TipoParametro</c>.</summary>
    public const string TipoParametroIncentivoPunto = "PUNTO";

    /// <summary>
    /// Valor de la columna <c>Parametro</c> en filas <c>Tipo=PUNTO</c> que llevan la cantidad de puntos en <c>Valor</c> (no confundir con <c>TipoParametro</c> en filas META).
    /// </summary>
    public const string ParametroFilaTipoPuntoCantidad = "CANTIDAD";

    /// <summary><c>TipoParametro</c> en filas <c>PUNTO</c>: puntos por venta nueva.</summary>
    public const string TipoParametroNumeroPuntos = "NUMERO_PUNTOS";

    /// <summary><c>TipoParametro</c> en filas <c>PUNTO</c>: puntos cuando la venta es upgrade.</summary>
    public const string TipoParametroNumeroPuntosUpgrade = "NUMERO_PUNTOS_UPGRADE";

    /// <summary><c>TipoParametro</c> en filas <c>PUNTO</c>: puntos venta nueva; <c>RelacionId</c> lista <c>IdGrupoProducto</c>.</summary>
    public const string TipoParametroNumeroPuntosPorGrupoProducto = "NUMERO_PUNTOS_POR_GRUPO_PRODUCTO";

    /// <summary><c>TipoParametro</c> en filas <c>PUNTO</c>: puntos upgrade; <c>RelacionId</c> lista <c>IdGrupoProducto</c>.</summary>
    public const string TipoParametroNumeroPuntosUpgradePorGrupoProducto = "NUMERO_PUNTOS_UPGRADE_POR_GRUPO_PRODUCTO";

    /// <summary><c>TipoParametro</c> en filas <c>PUNTO</c>: puntos venta nueva; <c>RelacionId</c> lista <c>IdProducto</c>.</summary>
    public const string TipoParametroNumeroPuntosPorProducto = "NUMERO_PUNTOS_POR_PRODUCTO";

    /// <summary><c>TipoParametro</c> en filas <c>PUNTO</c>: puntos upgrade; <c>RelacionId</c> lista <c>IdProducto</c>.</summary>
    public const string TipoParametroNumeroPuntosUpgradePorProducto = "NUMERO_PUNTOS_UPGRADE_POR_PRODUCTO";

    /// <summary>Valor de <c>TipoParametro</c> en filas META: umbrales de puntos (tramos).</summary>
    public const string TipoParametroMetaCantidad = "CANTIDAD";

    /// <summary>Valor de <c>TipoParametro</c> en filas META: comisión monetaria por tramo.</summary>
    public const string TipoParametroMetaValorMonetario = "VALOR_MONETARIO";

    /// <summary>
    /// Patrón <c>LIKE</c> sobre <c>IncentivoParametros.Tipo</c> para localizar filas de meta (p. ej. <c>%meta%</c> alineado a consultas manuales en BD).
    /// </summary>
    public const string PatronSqlLikeTipoContieneMeta = "%meta%";

    /// <summary>
    /// Patrón <c>LIKE</c> sobre <c>IncentivoParametros.Tipo</c> para filas de agrupación de catálogo (p. ej. <c>%agrupa%</c>).
    /// </summary>
    public const string PatronSqlLikeTipoContieneAgrupa = "%agrupa%";

    /// <summary>Clave en el objeto <c>parametros</c> del body hacia el motor: lista de umbrales.</summary>
    public const string ClaveParametrosMotorCantidad = "cantidad";

    /// <summary>Clave en el objeto <c>parametros</c> del body hacia el motor: lista de comisiones por tramo.</summary>
    public const string ClaveParametrosMotorValorMonetario = "valorMonetario";

    /// <summary>Clave en <c>parametrosRegla</c> con el total de puntos del vendedor en el período.</summary>
    public const string ClaveParametroReglaTotalPuntos = "totalPuntos";

    /// <summary>Tipo de fila en <c>IncentivoParametros</c> para catálogo de agrupación de ventas en informes por puntos.</summary>
    public const string TipoParametroIncentivoAgrupacion = "AGRUPACION";

    /// <summary><c>Parametro</c> numérico = <c>IdProducto</c> de la venta.</summary>
    public const string TipoParametroAgrupacionPorProducto = "AGRUPACION_POR_PRODUCTO";

    /// <summary><c>Parametro</c> numérico = <c>IdGrupoProducto</c> de la venta.</summary>
    public const string TipoParametroAgrupacionPorGrupoProducto = "AGRUPACION_POR_GRUPO_PRODUCTO";
}
