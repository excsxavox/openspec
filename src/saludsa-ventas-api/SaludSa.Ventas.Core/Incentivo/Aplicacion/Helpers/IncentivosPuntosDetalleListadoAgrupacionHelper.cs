using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Agrupa filas de detalle listado de incentivos por puntos por <see cref="IncentivosPuntosDetalleListadoFilaDto.IdVendedor"/>
/// (p. ej. tras unir varios meses en un mismo request HTTP). Dentro de cada vendedor, <see cref="IncentivosPuntosDetalleListadoFilaDto.DetallePorPlan"/>
/// se fusiona por <see cref="IncentivosPuntosDetallePlanDto.IdParametroAgrupacion"/> (o clave compuesta si es <see langword="null"/>).
/// </summary>
internal static class IncentivosPuntosDetalleListadoAgrupacionHelper
{
    /// <summary>
    /// Agrupa por vendedor preservando el orden de primera aparición de cada <c>IdVendedor</c> en <paramref name="filas"/>.
    /// </summary>
    public static List<IncentivosPuntosDetalleListadoFilaDto> AgruparPorIdVendedorPreservandoOrden(
        List<IncentivosPuntosDetalleListadoFilaDto> filas)
    {
        ArgumentNullException.ThrowIfNull(filas);
        if (filas.Count == 0)
        {
            return [];
        }

        var buckets = new Dictionary<Guid, List<IncentivosPuntosDetalleListadoFilaDto>>();
        var ordenIds = new List<Guid>();
        foreach (var fila in filas)
        {
            if (!buckets.TryGetValue(fila.IdVendedor, out var lista))
            {
                lista = [];
                buckets[fila.IdVendedor] = lista;
                ordenIds.Add(fila.IdVendedor);
            }

            lista.Add(fila);
        }

        return ordenIds.Select(id => CombinarGrupo(buckets[id])).ToList();
    }

    private static IncentivosPuntosDetalleListadoFilaDto CombinarGrupo(
        List<IncentivosPuntosDetalleListadoFilaDto> grupo)
    {
        var primera = grupo[0];
        var lugares = new List<IncentivoPuntosLugarVigenciaDto>();
        var planes = new List<IncentivosPuntosDetallePlanDto>();
        foreach (var f in grupo)
        {
            lugares.AddRange(f.LugaresConVigenciaZonificacion);
            planes.AddRange(f.DetallePorPlan);
        }

        var detallePorPlanAgrupado = AgruparDetallePorPlanPorParametroAgrupacion(planes);

        var (idPerfilUnico, idsPerfilConcat) = CombinarPerfiles(grupo);

        return new IncentivosPuntosDetalleListadoFilaDto
        {
            IdVendedor = primera.IdVendedor,
            IdPerfil = idPerfilUnico,
            IdsPerfilConcatenados = idsPerfilConcat,
            IdLugaresConcatenados = ConcatenarCsvTokensDeduplicado(grupo.Select(g => g.IdLugaresConcatenados)),
            LugaresConVigenciaZonificacion = lugares,
            DetallePorPlan = detallePorPlanAgrupado,
            ReferenciasCatalogo = CopiarListaReferencias(primera.ReferenciasCatalogo),
            TotalPuntosGanados = grupo.Sum(g => g.TotalPuntosGanados),
            TotalPuntosDigitalizados = grupo.Sum(g => g.TotalPuntosDigitalizados),
            TotalPuntosReglaMotor = grupo.Sum(g => g.TotalPuntosReglaMotor),
            NumeroVendedores = grupo.Sum(g => g.NumeroVendedores),
            NombreCompleto = primera.NombreCompleto,
            NumeroIdentificacion = primera.NumeroIdentificacion,
            Usuario = primera.Usuario,
            NombrePerfil = NormalizarNullable(ConcatenarCsvTokensDeduplicado(grupo.Select(g => g.NombrePerfil))),
            NombresLugaresConcatenados = NormalizarNullable(
                ConcatenarCsvTokensDeduplicado(grupo.Select(g => g.NombresLugaresConcatenados))),
            Comision = grupo.Sum(g => g.Comision)
        };
    }

    /// <summary>
    /// Agrupa ítems de <see cref="IncentivosPuntosDetallePlanDto"/> por <see cref="IncentivosPuntosDetallePlanDto.IdParametroAgrupacion"/>
    /// cuando tiene valor; si es <see langword="null"/>, la clave es plan + grupo + producto + bandera de agregación para no fusionar filas distintas.
    /// Metadatos descriptivos de la primera aparición; contadores y puntos se suman.
    /// </summary>
    private static List<IncentivosPuntosDetallePlanDto> AgruparDetallePorPlanPorParametroAgrupacion(
        List<IncentivosPuntosDetallePlanDto> planesEnOrden)
    {
        if (planesEnOrden.Count == 0)
        {
            return [];
        }

        var buckets = new Dictionary<ClaveAgrupacionDetallePlan, List<IncentivosPuntosDetallePlanDto>>();
        var ordenClaves = new List<ClaveAgrupacionDetallePlan>();
        foreach (var plan in planesEnOrden)
        {
            var clave = CrearClaveAgrupacionDetallePlan(plan);
            if (!buckets.TryGetValue(clave, out var lista))
            {
                lista = [];
                buckets[clave] = lista;
                ordenClaves.Add(clave);
            }

            lista.Add(plan);
        }

        return ordenClaves.Select(c => CombinarGrupoPlanesMismoParametro(buckets[c])).ToList();
    }

    private readonly record struct ClaveAgrupacionDetallePlan(
        bool PorIdParametroAgrupacion,
        Guid IdParametroAgrupacion,
        int IdPlan,
        int? IdGrupoProducto,
        int? IdProducto,
        bool EsAgregacionPorGrupoProducto);

    private static ClaveAgrupacionDetallePlan CrearClaveAgrupacionDetallePlan(IncentivosPuntosDetallePlanDto p)
    {
        if (p.IdParametroAgrupacion is { } idParam)
        {
            return new ClaveAgrupacionDetallePlan(true, idParam, 0, null, null, false);
        }

        return new ClaveAgrupacionDetallePlan(
            false,
            default,
            p.IdPlan,
            p.IdGrupoProducto,
            p.IdProducto,
            p.EsAgregacionPorGrupoProducto);
    }

    private static IncentivosPuntosDetallePlanDto CombinarGrupoPlanesMismoParametro(
        List<IncentivosPuntosDetallePlanDto> grupo)
    {
        var primera = grupo[0];
        return new IncentivosPuntosDetallePlanDto
        {
            IdPlan = primera.IdPlan,
            IdGrupoProducto = primera.IdGrupoProducto,
            IdProducto = primera.IdProducto,
            EsAgregacionPorGrupoProducto = primera.EsAgregacionPorGrupoProducto,
            IdParametroAgrupacion = primera.IdParametroAgrupacion,
            NombreProductoParametrizado = primera.NombreProductoParametrizado,
            VentasNuevasCobradas = grupo.Sum(x => x.VentasNuevasCobradas),
            UpgradesMesActualCobradas = grupo.Sum(x => x.UpgradesMesActualCobradas),
            UpgradesMesesAnterioresCobradas = grupo.Sum(x => x.UpgradesMesesAnterioresCobradas),
            UpgradesCobradasDigitalizadas = grupo.Sum(x => x.UpgradesCobradasDigitalizadas),
            VentasCobradasMesesAnteriores = grupo.Sum(x => x.VentasCobradasMesesAnteriores),
            VentasCobradasDigitalizadas = grupo.Sum(x => x.VentasCobradasDigitalizadas),
            PuntosGanadosVentas = grupo.Sum(x => x.PuntosGanadosVentas),
            PuntosGanadosUpgrades = grupo.Sum(x => x.PuntosGanadosUpgrades),
            PuntosGanadosPlan = grupo.Sum(x => x.PuntosGanadosPlan),
            TotalPuntosDigitalizadosPlan = grupo.Sum(x => x.TotalPuntosDigitalizadosPlan)
        };
    }

    private static (Guid? IdPerfilUnico, string? IdsPerfilConcatenados) CombinarPerfiles(
        List<IncentivosPuntosDetalleListadoFilaDto> grupo)
    {
        var ordenPerfiles = new List<Guid>();
        var visto = new HashSet<Guid>();
        foreach (var f in grupo)
        {
            if (f.IdPerfil is not { } pid)
            {
                continue;
            }

            if (visto.Add(pid))
            {
                ordenPerfiles.Add(pid);
            }
        }

        if (ordenPerfiles.Count == 0)
        {
            return (default(Guid?), default(string?));
        }

        var concat = string.Join(", ", ordenPerfiles.Select(p => p.ToString("D")));
        Guid? idUnico = ordenPerfiles.Count == 1 ? ordenPerfiles[0] : null;
        return (idUnico, concat);
    }

    private static List<ReferenciasCatalogoPuntosDto> CopiarListaReferencias(
        List<ReferenciasCatalogoPuntosDto> origen)
    {
        return origen.Count == 0 ? [] : [.. origen];
    }

    private static string? NormalizarNullable(string valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor;
    }

    /// <summary>
    /// Une valores que ya pueden contener comas, deduplicando tokens (trim, comparación ordinal sin distinguir mayúsculas).
    /// </summary>
    private static string ConcatenarCsvTokensDeduplicado(IEnumerable<string?> valores)
    {
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var partes = new List<string>();
        foreach (var valor in valores)
        {
            if (string.IsNullOrWhiteSpace(valor))
            {
                continue;
            }

            foreach (var token in valor.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (vistos.Add(token))
                {
                    partes.Add(token);
                }
            }
        }

        return string.Join(", ", partes);
    }
}
