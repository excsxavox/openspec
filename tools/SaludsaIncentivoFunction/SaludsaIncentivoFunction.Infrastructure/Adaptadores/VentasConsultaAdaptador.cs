using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Adaptador que consulta ventas con EF: agrupación granular (año, mes, vendedor, plan, grupo, producto) en memoria,
/// aplica factor por IdPlan desde parametros (Parametro = IdPlan, Valor = multiplicador) y agrupa final por año, mes, vendedor.
/// </summary>
public class VentasConsultaAdaptador : IVentasConsultaPort
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly string _nombreSecreto;
    private readonly ILoggerPort _loggerPort;

    public VentasConsultaAdaptador(
        IServicioKeyVault servicioKeyVault,
        string nombreSecreto,
        ILoggerPort loggerPort)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _nombreSecreto = nombreSecreto ?? throw new ArgumentNullException(nameof(nombreSecreto));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }

    public async Task<IEnumerable<VentaResumenInfo>> ConsultarResumenAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        // Filtro por vendedor: WHERE IdVendedor IN (IdsVendedores) si la lista tiene elementos
        var idsVendedoresSet = filtro.IdsVendedores != null && filtro.IdsVendedores.Count > 0
            ? filtro.IdsVendedores.ToHashSet()
            : null;

        // Consulta EF: solo columnas necesarias; agrupación granular y STRING_AGG equivalente en memoria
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

        // Primera agrupación en memoria: por Anio, Mes, IdVendedor, IdPlan, IdGrupoProducto, IdProducto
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

        // Factor por IdPlan: parametros con Parametro = IdPlan (string), Valor = multiplicador
        var factorPorIdPlan = ConstruirFactorPorIdPlan(filtro.Parametros);

        // Segunda agrupación: por Anio, Mes, IdVendedor → TotalVentas = SUM(Ventas * factor), IdLugaresConcatenados
        var resultado = AgruparPorVendedorMesAnio(granular, factorPorIdPlan);

        return resultado;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<VentaResumenHunterInfo>> ConsultarResumenHunterAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        var idsVendedoresSet = filtro.IdsVendedores != null && filtro.IdsVendedores.Count > 0
            ? filtro.IdsVendedores.ToHashSet()
            : null;

        var query = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.FechaVenta.Value >= filtro.FechaInicio
                && v.FechaVenta.Value < filtro.FechaFin
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)))
            .Select(v => new { v.IdVendedor, v.IdPlan });

        var datos = await query.ToListAsync(cancellationToken);

        var (idPlanTitularSolo, idPlanTitularFamilia) = ObtenerIdPlanesHunter(filtro.Parametros);

        var porVendedorPlan = datos
            .GroupBy(x => new { x.IdVendedor, x.IdPlan })
            .Select(g => new { g.Key.IdVendedor, g.Key.IdPlan, Cantidad = g.Count() })
            .ToList();

        var resultado = porVendedorPlan
            .GroupBy(x => x.IdVendedor)
            .Select(g =>
            {
                var ventasTitularSolo = g.Where(x => x.IdPlan == idPlanTitularSolo).Sum(x => x.Cantidad);
                var ventasTitularFamilia = g.Where(x => x.IdPlan == idPlanTitularFamilia).Sum(x => x.Cantidad);
                var totalVentas = g.Sum(x => x.Cantidad);
                return new VentaResumenHunterInfo
                {
                    IdVendedor = g.Key,
                    VentasTitularSolo = ventasTitularSolo,
                    VentasTitularFamilia = ventasTitularFamilia,
                    TotalVentas = totalVentas
                };
            })
            .OrderBy(r => r.IdVendedor)
            .ToList();

        return resultado;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalInfo>> ConsultarDetalleInternacionalAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        var idsVendedoresSet = filtro.IdsVendedores != null && filtro.IdsVendedores.Count > 0
            ? filtro.IdsVendedores.ToHashSet()
            : null;

        var query = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.FechaVenta.Value >= filtro.FechaInicio
                && v.FechaVenta.Value < filtro.FechaFin
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)))
            .Select(v => new { v.IdVendedor, v.IdPlan, v.IdLugar });

        var datos = await query.ToListAsync(cancellationToken);

        var puntosPorIdPlan = ConstruirPuntosPorIdPlan(filtro.Parametros);

        var porVendedorPlan = datos
            .GroupBy(x => new { x.IdVendedor, x.IdPlan })
            .Select(g => new
            {
                g.Key.IdVendedor,
                g.Key.IdPlan,
                Cantidad = g.Count(),
                IdLugares = g.Select(r => r.IdLugar).Distinct().ToList()
            })
            .ToList();

        var conPuntos = porVendedorPlan
            .Select(r =>
            {
                var puntos = puntosPorIdPlan.TryGetValue(r.IdPlan, out var p) ? p : 0;
                return new
                {
                    r.IdVendedor,
                    Puntos = r.Cantidad * puntos,
                    r.IdLugares
                };
            })
            .ToList();

        var resultado = conPuntos
            .GroupBy(x => x.IdVendedor)
            .Select(g => new DetalleIncentivosInternacionalInfo
            {
                IdVendedor = g.Key,
                TotalPuntos = g.Sum(x => x.Puntos),
                IdLugaresConcatenados = UnirIdLugaresDesdeGuids(g.SelectMany(x => x.IdLugares))
            })
            .OrderBy(r => r.IdVendedor)
            .ToList();

        return resultado;
    }

    /// <summary>
    /// Construye diccionario IdPlan -> Puntos desde parametros.
    /// La BD devuelve Parametro = plan_id (IdPlan como string) y Valor = puntos; se hace match por Parametro = IdPlan y se suma Valor.
    /// </summary>
    private static IReadOnlyDictionary<int, int> ConstruirPuntosPorIdPlan(IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        var dict = new Dictionary<int, int>();
        if (parametros == null)
            return dict;

        foreach (var p in parametros)
        {
            if (string.IsNullOrWhiteSpace(p.Parametro) || string.IsNullOrWhiteSpace(p.Valor))
                continue;
            if (!int.TryParse(p.Valor.Trim(), out var puntos))
                continue;
            if (!int.TryParse(p.Parametro.Trim(), out var idPlan))
                continue;

            dict[idPlan] = puntos;
        }

        return dict;
    }

    /// <summary>
    /// Concatena y unifica IdLugares (GUID) en string separado por coma.
    /// </summary>
    private static string? UnirIdLugaresDesdeGuids(IEnumerable<Guid> ids)
    {
        var list = ids.Where(x => x != Guid.Empty).Select(x => x.ToString()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return list.Count == 0 ? null : string.Join(",", list);
    }

    /// <summary>
    /// Obtiene IdPlan Titular Solo y Titular+Familia desde parametros (Parametro = IdPlanTitularSolo / IdPlanTitularFamilia).
    /// Si no se definen, se usa 0 (no se contará ninguna venta en esos tipos).
    /// </summary>
    private static (int IdPlanTitularSolo, int IdPlanTitularFamilia) ObtenerIdPlanesHunter(
        IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        const string claveTitularSolo = "IdPlanTitularSolo";
        const string claveTitularFamilia = "IdPlanTitularFamilia";

        var idPlanTitularSolo = 0;
        var idPlanTitularFamilia = 0;

        if (parametros == null)
            return (idPlanTitularSolo, idPlanTitularFamilia);

        foreach (var p in parametros)
        {
            if (string.IsNullOrWhiteSpace(p.Parametro) || string.IsNullOrWhiteSpace(p.Valor))
                continue;
            if (!int.TryParse(p.Valor.Trim(), out var valor))
                continue;
            if (string.Equals(p.Parametro.Trim(), claveTitularSolo, StringComparison.OrdinalIgnoreCase))
                idPlanTitularSolo = valor;
            else if (string.Equals(p.Parametro.Trim(), claveTitularFamilia, StringComparison.OrdinalIgnoreCase))
                idPlanTitularFamilia = valor;
        }

        return (idPlanTitularSolo, idPlanTitularFamilia);
    }

    /// <summary>
    /// Construye diccionario IdPlan (string) -> factor. Parametro = IdPlan, Valor = multiplicador.
    /// </summary>
    private static IReadOnlyDictionary<string, int> ConstruirFactorPorIdPlan(IReadOnlyList<ParametroIncentivoFiltro> parametros)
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
    /// Concatena y unifica IdLugares de varios segmentos (separados por coma).
    /// </summary>
    private static string? UnirIdLugares(IEnumerable<string?> segmentos)
    {
        var list = new List<string>();
        foreach (var s in segmentos)
        {
            if (string.IsNullOrWhiteSpace(s)) continue;
            foreach (var id in s!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!string.IsNullOrEmpty(id)) list.Add(id);
            }
        }
        if (list.Count == 0) return null;
        return string.Join(",", list.Distinct(StringComparer.OrdinalIgnoreCase));
    }
}
