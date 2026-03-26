using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

public partial class VentasConsultaAdaptador
{
    /// <inheritdoc />
    public async Task<IEnumerable<VentaResumenInfo>> ConsultarResumenAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        var zonas = await VentasConsultaAdaptadorZonificacion.CargarZonificacionActivaAsync(
            context,
            VentasConsultaAdaptadorZonificacion.CrearParametrosCargaZonificacionDesdeFiltro(filtro),
            cancellationToken);
        var idsVendedoresSet = VentasConsultaAdaptadorZonificacion.ResolverIdsVendedoresConsulta(filtro, zonas);

        var query = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.FechaVenta.Value >= filtro.FechaInicio
                && v.FechaVenta.Value < filtro.FechaFin
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)))
            .Select(v => new
            {
                Anio = v.FechaVenta!.Value.Year,
                Mes = v.FechaVenta!.Value.Month,
                v.IdVendedor,
                v.IdPlan,
                v.IdGrupoProducto,
                v.IdProducto,
                v.IdLugar
            });

        var datos = await query.ToListAsync(cancellationToken);

        var granular = datos
            .GroupBy(x => new { x.Anio, x.Mes, x.IdVendedor, x.IdPlan, x.IdGrupoProducto, x.IdProducto })
            .Select(g => new VentaResumenGranularRow
            {
                Anio = g.Key.Anio,
                Mes = g.Key.Mes,
                IdVendedor = g.Key.IdVendedor,
                IdPlan = g.Key.IdPlan,
                IdGrupoProducto = g.Key.IdGrupoProducto,
                IdProducto = g.Key.IdProducto,
                Ventas = g.Count(),
                IdLugaresAgg = string.Join(",", g.Select(r => r.IdLugar).Distinct())
            })
            .ToList();

        var factorPorIdPlan = ConstruirFactorPorIdPlan(filtro.Parametros);

        return AgruparPorVendedorMesAnio(granular, factorPorIdPlan);
    }

    /// <summary>
    /// Construye el mapa de multiplicadores por identificador de plan a partir de los parámetros del incentivo.
    /// </summary>
    /// <param name="parametros">Lista donde <c>Parametro</c> es el IdPlan (texto) y <c>Valor</c> el factor entero positivo.</param>
    /// <returns>Diccionario clave IdPlan (string, sin distinguir mayúsculas) y valor multiplicador; vacío si no hay datos válidos.</returns>
    private static IReadOnlyDictionary<string, int> ConstruirFactorPorIdPlan(IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        var dict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (parametros == null) return dict;
        foreach (var p in parametros)
        {
            if (string.IsNullOrWhiteSpace(p.Parametro) || string.IsNullOrWhiteSpace(p.Valor)) continue;
            if (int.TryParse(p.Valor.Trim(), out var factor) && factor > 0)
                dict[p.Parametro.Trim()] = factor;
        }
        return dict;
    }

    /// <summary>
    /// Agrupa las filas granulares por año, mes y vendedor aplicando el factor por plan y fusiona los identificadores de lugar.
    /// </summary>
    /// <param name="granular">Filas ya agrupadas por año, mes, vendedor, plan, grupo y producto con conteo de ventas.</param>
    /// <param name="factorPorIdPlan">Multiplicador por IdPlan (como string) para ponderar el conteo antes de sumar.</param>
    /// <returns>Lista ordenada por año y mes con totales ponderados y cadena de lugares concatenada.</returns>
    private static List<VentaResumenInfo> AgruparPorVendedorMesAnio(
        List<VentaResumenGranularRow> granular,
        IReadOnlyDictionary<string, int> factorPorIdPlan)
    {
        var grupos = granular
            .Select(r =>
            {
                var factor = factorPorIdPlan.TryGetValue(r.IdPlan.ToString(), out var n) ? n : 1;
                return new
                {
                    r.Anio,
                    r.Mes,
                    r.IdVendedor,
                    VentasPonderadas = r.Ventas * factor,
                    r.IdLugaresAgg
                };
            })
            .GroupBy(x => new { x.Anio, x.Mes, x.IdVendedor })
            .Select(g => new VentaResumenInfo
            {
                Anio = g.Key.Anio,
                Mes = g.Key.Mes,
                IdVendedor = g.Key.IdVendedor,
                TotalVentas = g.Sum(x => x.VentasPonderadas),
                IdLugaresConcatenados = UnirIdLugares(g.Select(x => x.IdLugaresAgg).Where(s => !string.IsNullOrEmpty(s)))
            })
            .OrderBy(r => r.Anio)
            .ThenBy(r => r.Mes)
            .ToList();

        return grupos;
    }

    /// <summary>
    /// Une varios fragmentos de identificadores de lugar (cada uno puede contener GUID separados por coma) en una sola lista única.
    /// </summary>
    /// <param name="segmentos">Cadenas parciales con IdLugar separados por coma, típicamente provenientes de agregaciones en memoria.</param>
    /// <returns>Cadena con GUID distintos separados por coma, o <c>null</c> si no queda ningún valor.</returns>
    private static string? UnirIdLugares(IEnumerable<string?> segmentos)
    {
        var opcionesSplit = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
        var ids = segmentos
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .SelectMany(s => s!.Split(',', opcionesSplit))
            .Where(id => !string.IsNullOrEmpty(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ids.Count == 0 ? null : string.Join(",", ids);
    }
}
