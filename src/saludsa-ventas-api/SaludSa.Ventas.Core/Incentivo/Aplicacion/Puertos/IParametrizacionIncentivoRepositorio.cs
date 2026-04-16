using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para obtener la parametrización de un incentivo desde la base de datos.
/// </summary>
public interface IParametrizacionIncentivoRepositorio
{
    /// <summary>
    /// Obtiene la parametrización del incentivo por código y opcionalmente por compañía.
    /// El vínculo <c>IncentivoApiRegla</c> y la <c>Regla</c> asociada se eligen según la vigencia de la regla:
    /// primero la regla cuyo rango <c>[FechaInicioVigencia, FechaFinVigencia]</c> contiene <paramref name="fechaVigencia"/>
    /// (límites inclusivos; fin nulo = abierta); si ninguna aplica, la última regla con fin nulo ordenada por inicio descendente.
    /// Los parámetros de incentivo con tipo <c>PLANES_HUNTER</c> se incluyen si están activos y vinculados (sin filtrar por <c>VigenciaDesde</c>/<c>VigenciaHasta</c>).
    /// El resto de parámetros se filtran por vigencia en <c>IncentivoParametros</c> respecto a <paramref name="fechaVigencia"/>.
    /// Si <paramref name="idCompania"/> tiene valor, además solo se incluyen filas cuyo <c>IncentivoParametros.IdCompania</c> coincide con ese GUID.
    /// </summary>
    /// <param name="codigo">Código del incentivo</param>
    /// <param name="idCompania">Identificador de compañía (null para ignorar filtro en <c>Incentivo</c> y en <c>IncentivoParametros.IdCompania</c>)</param>
    /// <param name="fechaVigencia">Fecha de referencia para elegir <c>Regla</c> y para vigencia de parámetros distintos de <c>PLANES_HUNTER</c></param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Parametrización o null si no existe incentivo, vínculo API-regla o regla aplicable</returns>
    Task<ParametrizacionIncentivoDto?> ObtenerPorCodigoAsync(
        string codigo,
        Guid? idCompania,
        DateOnly fechaVigencia,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los parámetros vigentes del incentivo por código sin exigir API ni regla (solo <c>Incentivo</c> + <c>IncentivoParametros</c>).
    /// Si <paramref name="idCompania"/> tiene valor, solo se incluyen filas con <c>IncentivoParametros.IdCompania</c> igual a ese GUID.
    /// </summary>
    /// <param name="codigo">Código del incentivo.</param>
    /// <param name="idCompania">Identificador de compañía (null para ignorar filtro en <c>Incentivo</c> y en <c>IncentivoParametros.IdCompania</c>).</param>
    /// <param name="fechaVigencia">Fecha para vigencia de parámetros (excepto tipo <c>PLANES_HUNTER</c>, siempre incluidos si activos).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista vacía si el incentivo no existe; en caso contrario los parámetros vigentes.</returns>
    Task<List<ParametroIncentivoDto>> ObtenerParametrosPorCodigoIncentivoAsync(
        string codigo,
        Guid? idCompania,
        DateOnly fechaVigencia,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene filas de <c>IncentivoParametros</c> por compañía, valores de <c>TipoParametro</c> y solapamiento de vigencia con un rango de fechas
    /// (sin join a <c>Incentivo</c> ni <c>IncentivoParametroIncentivo</c>).
    /// Una fila aplica si <c>VigenciaDesde</c> ≤ fin del rango y (<c>VigenciaHasta</c> es null o <c>VigenciaHasta</c> ≥ inicio del rango).
    /// </summary>
    /// <param name="idCompania">Compañía Nexsa (<c>IdCompania</c> en la tabla).</param>
    /// <param name="tiposParametro">Valores exactos del campo <c>TipoParametro</c> (p. ej. comisión ejecutivo para motor).</param>
    /// <param name="fechaInicioRango">Inicio del periodo del informe (inclusive).</param>
    /// <param name="fechaFinRango">Fin del periodo del informe (inclusive).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Filas activas que cumplen criterios.</returns>
    Task<List<ParametroIncentivoDto>> ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
        Guid idCompania,
        IReadOnlyCollection<string> tiposParametro,
        DateOnly fechaInicioRango,
        DateOnly fechaFinRango,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene parámetros de meta por ejecutivo: <c>Parametro</c> <c>MetaVentasPorEjecutivo</c> con <c>Tipo</c>/<c>TipoParametro</c> presupuesto;
    /// <c>Parametro</c> <c>MetaPuntosGerenteNivel1</c> con presupuesto o <c>PUNTO</c> (insensible a mayúsculas en todos los textos); vigencia que solapa el rango.
    /// </summary>
    /// <param name="idCompania">Compañía Nexsa.</param>
    /// <param name="fechaInicioRango">Inicio del rango solicitado (inclusive).</param>
    /// <param name="fechaFinRango">Fin del rango solicitado (inclusive).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Filas con <see cref="ParametroIncentivoDto.VigenciaDesde"/> y <see cref="ParametroIncentivoDto.VigenciaHasta"/> informadas.</returns>
    Task<List<ParametroIncentivoDto>> ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync(
        Guid idCompania,
        DateOnly fechaInicioRango,
        DateOnly fechaFinRango,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene filas <c>IncentivoParametros</c> con <c>Tipo</c> META, <c>Parametro</c> <c>CMP_NUMERO_METAS</c>, <c>IdCompania</c>,
    /// <c>VigenciaHasta</c> nula (vigencia abierta), activas y no eliminadas. Sirve para elegir la fila vigente por mes según <c>VigenciaDesde</c>.
    /// </summary>
    /// <param name="idCompania">Compañía Nexsa.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de parámetros (puede incluir varios perfiles; el llamador filtra por perfil asesor).</returns>
    Task<List<ParametroIncentivoDto>> ObtenerParametrosMetaCmpNumeroMetasVigenciaAbiertaPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lee <c>Incentivos.IncentivoParametros</c> en dos consultas alineadas a filtros manuales:
    /// (1) <c>Tipo</c> como <c>LIKE '%meta%'</c>, <c>TipoParametro</c> <c>VALOR_MONETARIO</c>, <c>VigenciaHasta</c> nula;
    /// (2) mismo <c>LIKE</c> en <c>Tipo</c>, <c>TipoParametro</c> <c>CANTIDAD</c>, <c>VigenciaHasta</c> nula.
    /// Solo filas activas y no eliminadas. Siempre restringe por <c>IdCompania</c> (mismo GUID que envía el front en <c>idCompania</c>/<c>companiaId</c> de Ventas).
    /// Devuelve grupos por <c>IdPerfil</c> con <c>TramosMeta</c>: cada tramo empareja <c>VALOR_MONETARIO</c> y <c>CANTIDAD</c> por el sufijo numérico de <c>Parametro</c> (sin sufijo = 0).
    /// </summary>
    /// <param name="idCompania">Compañía Nexsa (<c>Ventas.IdCompania</c>); obligatorio.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de grupos por perfil; vacía si no hay filas en ninguna consulta.</returns>
    Task<List<IncentivoParametrosMetaPorPerfilGrupoDto>> ObtenerParametrosMetaValorMonetarioYCantidadVigenciaAbiertaAgrupadosPorIdPerfilAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene en una sola consulta las filas necesarias para la tarjeta «valor por producto (puntos)»:
    /// <c>Tipo</c> como <c>LIKE '%agrupa%'</c> (incluye <c>AGRUPACION</c> con <c>TipoParametro</c> <c>AGRUPACION_POR_PRODUCTO</c> / <c>AGRUPACION_POR_GRUPO_PRODUCTO</c> para segmentar por <c>IdProducto</c> o <c>IdGrupoProducto</c>)
    /// y, además, filas <c>Tipo=PUNTO</c> con <c>Parametro=CANTIDAD</c> y <c>TipoParametro</c> <c>NUMERO_PUNTOS</c> o <c>NUMERO_PUNTOS_UPGRADE</c>
    /// para enlazar por <c>RelacionId</c> (ids de plan en esas filas). Misma base que meta: activas, no eliminadas, <c>VigenciaHasta</c> nula, <c>IdCompania</c>.
    /// </summary>
    /// <param name="idCompania">Compañía Nexsa.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista para armar el catálogo con <c>IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper</c> y filtro <c>TipoContieneAgrupa</c>.</returns>
    Task<List<ParametroIncentivoDto>> ObtenerParametrosAgrupacionCatalogoYPuntosNumeroPuntosVigenciaAbiertaPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);
}
