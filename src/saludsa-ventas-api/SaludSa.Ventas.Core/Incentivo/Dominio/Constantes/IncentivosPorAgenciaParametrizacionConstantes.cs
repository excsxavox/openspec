namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Claves de parametrización en <c>Incentivos.IncentivoParametros</c> para el incentivo por agencia (conteo de ejecutivos desde zonificación).
/// Alineado al modelo funcional «Internacional» (presupuesto en puntos y umbrales por nivel para gerente de agencia).
/// </summary>
public static class IncentivosPorAgenciaParametrizacionConstantes
{
    /// <summary>Código del incentivo en <c>Incentivos.Incentivo</c>.</summary>
    public const string CodigoIncentivo = "IncentivosPorAgencia";

    /// <summary>
    /// Código de tipo de fila de presupuesto en <c>Tipo</c> o <c>TipoParametro</c> (comparación insensible a mayúsculas; p. ej. <c>PRESUPUESTO</c> en BD).
    /// </summary>
    public const string TipoParametroPresupuesto = "presupuesto";

    /// <summary>
    /// Valor de <c>Tipo</c> o <c>TipoParametro</c> en <c>IncentivoParametros</c> para filas de meta en puntos (p. ej. <c>PUNTO</c> en BD migrada).
    /// Aplica solo a <see cref="ParametroMetaPuntosGerenteNivel1"/> en <c>ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync</c>.
    /// </summary>
    public const string TipoParametroPunto = "PUNTO";

    /// <summary>
    /// Prefijo de <c>Parametro</c> en <c>IncentivoParametros</c> para puntos por producto resueltos vía catálogo de planes (Affinity).
    /// Ej.: <c>ProductoPuntos_FamiliaProtegida</c>.
    /// </summary>
    public const string PrefijoParametroProductoPuntos = "ProductoPuntos_";

    /// <summary>
    /// Nombre del parámetro cuyo valor lista códigos de perfil separados por coma (ej. GERENTE,COMISIONA).
    /// </summary>
    public const string ParametroPerfilesEjecutivosZonificacion = "ZonificacionPerfilesEjecutivos";

    /// <summary>
    /// Puntos meta nivel 1 por ejecutivo/vendedor (gerente de agencia) en <c>IncentivoParametros</c> (ej. valor 15).
    /// Fila «Gerente agencia – Nivel 1 (meta puntos)»: <c>Parametro</c> = <c>MetaPuntosGerenteNivel1</c>.
    /// La meta del período en la API es <c>Valor × número de ejecutivos</c> del mes en agencia.
    /// Tiene prioridad sobre <see cref="ParametroMetaVentasMensualAgencia"/> y <see cref="ParametroMetaVentasPorEjecutivo"/>.
    /// </summary>
    public const string ParametroMetaPuntosGerenteNivel1 = "MetaPuntosGerenteNivel1";

    /// <summary>
    /// Parámetro tipo <see cref="TipoParametroPresupuesto"/> con meta de ventas mensual fija para la agencia (mismo valor cada mes si aplica).
    /// Si existe, tiene prioridad sobre <see cref="ParametroMetaVentasPorEjecutivo"/>.
    /// </summary>
    public const string ParametroMetaVentasMensualAgencia = "MetaVentasMensualAgencia";

    /// <summary>
    /// Parámetro tipo <see cref="TipoParametroPresupuesto"/> con meta de ventas unitaria por ejecutivo; la meta del mes es este valor × número de ejecutivos del mes.
    /// </summary>
    public const string ParametroMetaVentasPorEjecutivo = "MetaVentasPorEjecutivo";

    /// <summary>
    /// Valor de <c>TipoParametro</c> en <c>IncentivoParametros</c> para filas cuyo <c>Parametro</c> es <c>IdPlan</c> y el valor son puntos de upgrade (misma convención que el informe Internacional).
    /// </summary>
    public const string TipoParametroPuntosPlanUpgrade = "UPGRADE";

    /// <summary>
    /// Valor de <c>Tipo</c> en <c>IncentivoParametros</c> para metas numéricas (p. ej. <c>META</c> en BD).
    /// </summary>
    public const string TipoMetaIncentivoParametro = "META";

    /// <summary>
    /// Parámetro de meta de número de ventas por asesor (valor unitario × número de vendedores del presupuesto).
    /// </summary>
    public const string ParametroCmpNumeroMetas = "CMP_NUMERO_METAS";

    /// <summary>
    /// Valor de <c>Tipo</c> en <c>IncentivoParametros</c> para filas que acotan el universo de ventas por producto o grupo de producto (puntos y conteos CUB).
    /// </summary>
    public const string TipoParametroIncentivoAgrupacion = "AGRUPACION";

    /// <summary>
    /// <c>TipoParametro</c>: el campo <c>Parametro</c> es <c>IdGrupoProducto</c> en <c>Ventas</c>.
    /// </summary>
    public const string TipoParametroAgrupacionPorGrupoProducto = "AGRUPACION_POR_GRUPO_PRODUCTO";

    /// <summary>
    /// <c>TipoParametro</c>: el campo <c>Parametro</c> es <c>IdPlan</c> (producto) en <c>Ventas</c>.
    /// </summary>
    public const string TipoParametroAgrupacionPorProducto = "AGRUPACION_POR_PRODUCTO";
}
