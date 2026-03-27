namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Constantes y utilidades para parámetros API de metadato Internacional (catálogo de grupos y exclusiones).
/// </summary>
public static class InternacionalMetadatoParametros
{
    /// <summary>Filas con Parametro = IdGrupoProducto y nombre en Valor/Descripcion.</summary>
    public const string TipoParametroCatalogoGrupoProducto = "INTERNACIONAL_CATALOGO_GRUPO_PRODUCTO";

    /// <summary>Parametro = IdPlan, Valor = IdProducto; aplica solo con IdGrupoProducto = <see cref="IdGrupoProductoFamiliaProtegida"/>.</summary>
    public const string TipoParametroExclusionGrupo3PorPlanProducto = "INTERNACIONAL_GRUPO3_EXCLUIR_AGRUPACION_POR_PLAN";

    /// <summary>Grupo Familia Protegida en catálogo.</summary>
    public const int IdGrupoProductoFamiliaProtegida = 3;

    /// <summary>Fila agregada por grupo: <c>IdPlan</c> sintético.</summary>
    public const int IdPlanSinteticoAgregacionGrupo = 0;

    /// <summary>Indica si <paramref name="tipoParametro"/> es metadato Internacional (no puntos por plan).</summary>
    public static bool EsMetadatoInternacional(string? tipoParametro) =>
        EsCatalogoGrupoProducto(tipoParametro) || EsExclusionGrupo3PorPlanProducto(tipoParametro);

    /// <summary>Indica catálogo de IdGrupoProducto.</summary>
    public static bool EsCatalogoGrupoProducto(string? tipoParametro) =>
        string.Equals(
            tipoParametro?.Trim(),
            TipoParametroCatalogoGrupoProducto,
            StringComparison.OrdinalIgnoreCase);

    /// <summary>Indica exclusión de agrupación Familia Protegida (plan + producto).</summary>
    public static bool EsExclusionGrupo3PorPlanProducto(string? tipoParametro) =>
        string.Equals(
            tipoParametro?.Trim(),
            TipoParametroExclusionGrupo3PorPlanProducto,
            StringComparison.OrdinalIgnoreCase);

    /// <summary>Ids de grupo declarados en el catálogo (Parametro numérico).</summary>
    public static HashSet<int> ObtenerIdsGrupoCatalogo(IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var conjunto = new HashSet<int>();
        foreach (var p in parametros)
        {
            if (!EsCatalogoGrupoProducto(p.TipoParametro) || string.IsNullOrWhiteSpace(p.Parametro))
                continue;
            if (int.TryParse(p.Parametro.Trim(), out var idGrupo))
                conjunto.Add(idGrupo);
        }

        return conjunto;
    }

    /// <summary>Pares (IdPlan, IdProducto) de exclusiones del grupo Familia Protegida.</summary>
    public static HashSet<(int IdPlan, int IdProducto)> ObtenerExclusionesPlanProductoGrupo3(
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var conjunto = new HashSet<(int, int)>();
        foreach (var p in parametros)
        {
            if (!EsExclusionGrupo3PorPlanProducto(p.TipoParametro))
                continue;
            if (string.IsNullOrWhiteSpace(p.Parametro) || string.IsNullOrWhiteSpace(p.Valor))
                continue;
            if (int.TryParse(p.Parametro.Trim(), out var idPlan) && int.TryParse(p.Valor.Trim(), out var idProducto))
                conjunto.Add((idPlan, idProducto));
        }

        return conjunto;
    }

    /// <summary>Venta del grupo Familia Protegida que coincide con una exclusión parametrizada.</summary>
    public static bool EsVentaExcluidaDeAgrupacionGrupoFamiliaProtegida(
        int idGrupoProducto,
        int idPlan,
        int idProducto,
        IReadOnlySet<(int IdPlan, int IdProducto)> exclusiones) =>
        idGrupoProducto == IdGrupoProductoFamiliaProtegida
        && exclusiones.Contains((idPlan, idProducto));

    /// <summary>
    /// Lista Id + Nombre desde parámetros: filas de catálogo (Id = Parametro) y exclusiones (Id = Valor = IdProducto).
    /// </summary>
    public static IReadOnlyList<ReferenciaCatalogoInternacionalItem> ConstruirReferenciasCatalogo(
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var lista = new List<ReferenciaCatalogoInternacionalItem>();
        foreach (var p in parametros)
        {
            if (EsCatalogoGrupoProducto(p.TipoParametro)
                && !string.IsNullOrWhiteSpace(p.Parametro))
            {
                lista.Add(new ReferenciaCatalogoInternacionalItem
                {
                    Id = p.Parametro!.Trim(),
                    Nombre = PrimeraCadenaNoVacia(p.Descripcion, p.Valor, p.Parametro),
                    TipoParametro = TipoParametroCatalogoGrupoProducto
                });
            }
            else if (EsExclusionGrupo3PorPlanProducto(p.TipoParametro)
                     && !string.IsNullOrWhiteSpace(p.Valor))
            {
                lista.Add(new ReferenciaCatalogoInternacionalItem
                {
                    Id = p.Valor!.Trim(),
                    Nombre = PrimeraCadenaNoVacia(p.Descripcion, p.Valor, p.Parametro),
                    TipoParametro = TipoParametroExclusionGrupo3PorPlanProducto
                });
            }
        }

        return lista;
    }

    /// <summary>
    /// Nombre mostrable según parámetros: exclusión Familia Protegida, agregado por grupo o catálogo por IdGrupoProducto.
    /// </summary>
    public static string? ResolverNombreProductoParametrizado(
        int idPlan,
        int idGrupoProducto,
        int idProducto,
        IReadOnlyList<ParametroIncentivoFiltro> parametros) =>
        TryResolverNombrePorExclusionGrupo3PlanProducto(idPlan, idGrupoProducto, idProducto, parametros)
        ?? TryResolverNombrePorCatalogoGrupoProducto(idGrupoProducto, parametros);

    /// <summary>
    /// Si la venta es Familia Protegida con producto definido, busca nombre en filas de exclusión (plan + producto).
    /// </summary>
    private static string? TryResolverNombrePorExclusionGrupo3PlanProducto(
        int idPlan,
        int idGrupoProducto,
        int idProducto,
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        if (idGrupoProducto != IdGrupoProductoFamiliaProtegida || idProducto <= 0)
            return null;

        foreach (var p in parametros)
        {
            if (!EsExclusionGrupo3PorPlanProducto(p.TipoParametro))
                continue;
            if (!int.TryParse(p.Parametro?.Trim(), out var idPlanParam)
                || !int.TryParse(p.Valor?.Trim(), out var idProductoParam))
                continue;
            if (idPlanParam == idPlan && idProductoParam == idProducto)
                return PrimeraCadenaNoVacia(p.Descripcion, p.Valor);
        }

        return null;
    }

    /// <summary>
    /// Nombre desde catálogo <see cref="TipoParametroCatalogoGrupoProducto"/> para el <paramref name="idGrupoProducto"/> indicado.
    /// </summary>
    private static string? TryResolverNombrePorCatalogoGrupoProducto(
        int idGrupoProducto,
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        if (idGrupoProducto <= 0)
            return null;

        foreach (var p in parametros)
        {
            if (!EsCatalogoGrupoProducto(p.TipoParametro))
                continue;
            if (int.TryParse(p.Parametro?.Trim(), out var g) && g == idGrupoProducto)
                return PrimeraCadenaNoVacia(p.Descripcion, p.Valor);
        }

        return null;
    }

    private static string PrimeraCadenaNoVacia(params string?[] candidatos)
    {
        foreach (var c in candidatos)
        {
            if (!string.IsNullOrWhiteSpace(c))
                return c.Trim();
        }

        return string.Empty;
    }
}
