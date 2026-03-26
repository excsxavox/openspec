using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que resuelve IDs de productos a nombres consultando Fabric (DimProductos, CuotasCobradas, MetricaVentaEjecutivo).
/// </summary>
public sealed class ResolverNombresProductosServicio : IResolverNombresProductosServicio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;

    /// <summary>
    /// Inicializa el servicio con la factoría de contexto de Fabric.
    /// </summary>
    public ResolverNombresProductosServicio(IFabricDbContextFactory<ReportesDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
    }

    /// <inheritdoc />
    public async Task<string?> ResolverNombresProductosAsync(
        string? productosValor,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(productosValor) || EsTodos(productosValor))
        {
            return productosValor;
        }

        var ids = ParsearIdsProductos(productosValor);
        if (ids.Count == 0)
        {
            return productosValor;
        }

        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var nombresResueltos = await ResolverNombresDesdeFuentesAsync(context, ids, cancellationToken);
        return nombresResueltos ?? productosValor;
    }

    /// <summary>
    /// Intenta resolver los nombres desde DimProductos, CuotasCobradas o MetricaVentaEjecutivo (por prioridad).
    /// </summary>
    private static async Task<string?> ResolverNombresDesdeFuentesAsync(
        ReportesDbContext context,
        List<int> ids,
        CancellationToken cancellationToken)
    {
        var desdeDim = await ObtenerNombresDesdeDimProductosAsync(context, ids, cancellationToken);
        if (desdeDim != null) return desdeDim;

        var desdeCuotas = await ObtenerNombresDesdeCuotasCobradasAsync(context, ids, cancellationToken);
        if (desdeCuotas != null) return desdeCuotas;

        return await ObtenerNombresDesdeMetricasVentasAsync(context, ids, cancellationToken);
    }

    private static async Task<string?> ObtenerNombresDesdeDimProductosAsync(
        ReportesDbContext context,
        List<int> ids,
        CancellationToken cancellationToken)
    {
        var registros = await context.DimProductos
            .AsNoTracking()
            .Where(p => p.IdProducto != null && p.Producto != null && ids.Contains(p.IdProducto.Value))
            .Select(p => new { p.IdProducto, p.Producto })
            .Distinct()
            .ToListAsync(cancellationToken);
        return FormatearNombresDesdeRegistros(registros, ids, x => x.IdProducto!.Value, x => x.Producto!);
    }

    private static async Task<string?> ObtenerNombresDesdeCuotasCobradasAsync(
        ReportesDbContext context,
        List<int> ids,
        CancellationToken cancellationToken)
    {
        var registros = await context.CuotasCobradas
            .AsNoTracking()
            .Where(c => c.IdProducto != null && c.CmpProducto != null && ids.Contains(c.IdProducto.Value))
            .Select(c => new { c.IdProducto, c.CmpProducto })
            .Distinct()
            .ToListAsync(cancellationToken);
        return FormatearNombresDesdeRegistros(registros, ids, x => x.IdProducto!.Value, x => x.CmpProducto!);
    }

    private static async Task<string?> ObtenerNombresDesdeMetricasVentasAsync(
        ReportesDbContext context,
        List<int> ids,
        CancellationToken cancellationToken)
    {
        var registros = await context.MetricasVentasEjecutivo
            .AsNoTracking()
            .Where(m => m.IdProducto != null && m.NombreProducto != null && ids.Contains(m.IdProducto.Value))
            .Select(m => new { m.IdProducto, m.NombreProducto })
            .Distinct()
            .ToListAsync(cancellationToken);
        return FormatearNombresDesdeRegistros(registros, ids, x => x.IdProducto!.Value, x => x.NombreProducto!);
    }

    private static string? FormatearNombresDesdeRegistros<T>(
        List<T> registros,
        List<int> ids,
        Func<T, int> selectorId,
        Func<T, string> selectorNombre)
    {
        if (registros.Count == 0) return null;
        var dict = registros.ToDictionary(selectorId, selectorNombre);
        return string.Join(", ", ids.Select(id => dict.TryGetValue(id, out var n) ? n : id.ToString()));
    }

    private static bool EsTodos(string valor)
    {
        return valor.Trim().Equals("Todos", StringComparison.OrdinalIgnoreCase);
    }

    private static List<int> ParsearIdsProductos(string valor)
    {
        var ids = new List<int>();
        foreach (var part in valor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out var id) && id > 0)
            {
                ids.Add(id);
            }
            else
            {
                return new List<int>();
            }
        }

        return ids;
    }
}
