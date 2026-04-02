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

    /// <summary>Grupo FAMILIA PROTEGIDA NÓMINA: ventas de este grupo no cuentan en el detalle internacional.</summary>
    public const int IdGrupoProductoFamiliaProtegidaNomina = 39;

    /// <summary><c>Parametro</c> = IdPlan que admite upgrades (p. ej. Familia Protegida Plus).</summary>
    public const string TipoParametroPlanAdmiteUpgrade = "INTERNACIONAL_PLAN_ADMITE_UPGRADE";

    /// <summary>Fila agregada por grupo: <c>IdPlan</c> sintético.</summary>
    public const int IdPlanSinteticoAgregacionGrupo = 0;

    /// <summary>Plan Familia Protegida Plus por defecto si no hay parámetro explícito de upgrade.</summary>
    public const int IdPlanFamiliaProtegidaPlusPorDefecto = 26;

    /// <summary>IdPlan en parametrización de exclusión para Familia Protegida base (no confundir con <see cref="IdGrupoProductoFamiliaProtegida"/>).</summary>
    public const int IdPlanFamiliaProtegidaBase = 3;

    /// <summary>IdProducto en parametrización de exclusión para Familia Protegida base.</summary>
    public const int IdProductoFamiliaProtegidaBase = 1;

    /// <summary>IdProducto Familia Protegida Plus (parametrización común con plan 26).</summary>
    public const int IdProductoFamiliaProtegidaPlus = 16;

    private const string NombreExclusionDefectoFamiliaBase = "Familia Protegida";
    private const string NombreExclusionDefectoFamiliaPlus = "Familia Protegida Plus";

    /// <summary>Indica si <paramref name="tipoParametro"/> es metadato Internacional (no puntos por plan).</summary>
    public static bool EsMetadatoInternacional(string? tipoParametro) =>
        EsCatalogoGrupoProducto(tipoParametro)
        || EsExclusionGrupo3PorPlanProducto(tipoParametro)
        || EsPlanAdmiteUpgrade(tipoParametro);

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

    /// <summary>Indica fila que marca un plan con posibilidad de upgrades.</summary>
    public static bool EsPlanAdmiteUpgrade(string? tipoParametro) =>
        string.Equals(
            tipoParametro?.Trim(),
            TipoParametroPlanAdmiteUpgrade,
            StringComparison.OrdinalIgnoreCase);

    /// <summary>Ids de plan declarados con <see cref="TipoParametroPlanAdmiteUpgrade"/>.</summary>
    public static HashSet<int> ObtenerIdsPlanAdmiteUpgrade(IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var conjunto = new HashSet<int>();
        if (parametros == null)
            return conjunto;
        foreach (var p in parametros)
        {
            if (!EsPlanAdmiteUpgrade(p.TipoParametro) || string.IsNullOrWhiteSpace(p.Parametro))
                continue;
            if (int.TryParse(p.Parametro.Trim(), out var idPlan))
                conjunto.Add(idPlan);
        }

        return conjunto;
    }

    /// <summary>
    /// Indica si el registro (plan/producto) admite upgrades: parámetro explícito o plan Plus por defecto.
    /// </summary>
    public static bool PlanAdmiteUpgrade(
        int idPlan,
        int? idProducto,
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var explicitos = ObtenerIdsPlanAdmiteUpgrade(parametros);
        if (explicitos.Count > 0)
            return explicitos.Contains(idPlan);

        return idPlan == IdPlanFamiliaProtegidaPlusPorDefecto
            || (idProducto.HasValue && idProducto.Value == IdProductoFamiliaProtegidaPlus);
    }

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
                    TipoParametro = TipoParametroCatalogoGrupoProducto,
                    CalculoExtra = p.CalculoExtra
                });
            }
            else if (EsExclusionGrupo3PorPlanProducto(p.TipoParametro)
                     && !string.IsNullOrWhiteSpace(p.Valor))
            {
                lista.Add(new ReferenciaCatalogoInternacionalItem
                {
                    Id = p.Valor!.Trim(),
                    Nombre = ResolverNombreLegibleExclusionGrupo3(p),
                    TipoParametro = TipoParametroExclusionGrupo3PorPlanProducto,
                    CalculoExtra = p.CalculoExtra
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
        IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        if (parametros == null || parametros.Count == 0)
            return null;

        return TryResolverNombrePorExclusionGrupo3PlanProducto(idPlan, idGrupoProducto, idProducto, parametros)
            ?? TryResolverNombrePorCatalogoGrupoProducto(idGrupoProducto, parametros)
            ?? TryEtiquetaFamiliaProtegidaSiFaltaFilaCatalogoGrupo3(idGrupoProducto, parametros);
    }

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
                return ResolverNombreLegibleExclusionGrupo3(p);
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

    /// <summary>
    /// Si <paramref name="idGrupoProducto"/> es Familia Protegida y en parámetros no hay fila
    /// <see cref="TipoParametroCatalogoGrupoProducto"/> para el grupo 3, devuelve la etiqueta por defecto.
    /// Evita <c>null</c> cuando en BDD solo existen catálogos para otros grupos (13, 46, …) y faltó insertar la fila del 3.
    /// </summary>
    private static string? TryEtiquetaFamiliaProtegidaSiFaltaFilaCatalogoGrupo3(
        int idGrupoProducto,
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        if (idGrupoProducto != IdGrupoProductoFamiliaProtegida)
            return null;

        var idsEnCatalogo = ObtenerIdsGrupoCatalogo(parametros);
        if (idsEnCatalogo.Contains(IdGrupoProductoFamiliaProtegida))
            return null;

        return NombreExclusionDefectoFamiliaBase;
    }

    /// <summary>
    /// Nombre para UI y <see cref="ReferenciaCatalogoInternacionalItem"/>: prioriza BDD; si no hay descripción (p. ej. GraphQL sin el campo),
    /// usa etiquetas por par plan/producto alineadas a la parametrización estándar.
    /// </summary>
    private static string ResolverNombreLegibleExclusionGrupo3(ParametroIncentivoFiltro p)
    {
        var desdeBdd = PrimeraCadenaNoVacia(p.Descripcion);
        if (!string.IsNullOrWhiteSpace(desdeBdd))
            return desdeBdd;

        if (int.TryParse(p.Parametro?.Trim(), out var idPlan)
            && int.TryParse(p.Valor?.Trim(), out var idProducto))
        {
            var porDefecto = NombrePorDefectoExclusionGrupo3PlanProducto(idPlan, idProducto);
            if (!string.IsNullOrWhiteSpace(porDefecto))
                return porDefecto;
        }

        return PrimeraCadenaNoVacia(p.Valor, p.Parametro);
    }

    private static string? NombrePorDefectoExclusionGrupo3PlanProducto(int idPlan, int idProducto)
    {
        if (idPlan == IdPlanFamiliaProtegidaBase && idProducto == IdProductoFamiliaProtegidaBase)
            return NombreExclusionDefectoFamiliaBase;
        if (idPlan == IdPlanFamiliaProtegidaPlusPorDefecto && idProducto == IdProductoFamiliaProtegidaPlus)
            return NombreExclusionDefectoFamiliaPlus;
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
