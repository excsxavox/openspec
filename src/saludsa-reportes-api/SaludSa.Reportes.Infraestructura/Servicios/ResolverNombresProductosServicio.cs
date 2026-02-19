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

        // Prioridad 1: DimProductos (tabla de dimensiones)
        var nombresDesdeDim = await context.DimProductos
            .AsNoTracking()
            .Where(p => p.IdProducto != null && p.Producto != null && ids.Contains(p.IdProducto.Value))
            .Select(p => new { p.IdProducto, p.Producto })
            .Distinct()
            .ToListAsync(cancellationToken);

        if (nombresDesdeDim.Count > 0)
        {
            var dict = nombresDesdeDim.ToDictionary(x => x.IdProducto!.Value, x => x.Producto!);
            return string.Join(", ", ids.Select(id => dict.TryGetValue(id, out var n) ? n : id.ToString()));
        }

        // Prioridad 2: CuotasCobradas (tiene CmpProducto)
        var nombresDesdeCuotas = await context.CuotasCobradas
            .AsNoTracking()
            .Where(c => c.IdProducto != null && c.CmpProducto != null && ids.Contains(c.IdProducto.Value))
            .Select(c => new { c.IdProducto, c.CmpProducto })
            .Distinct()
            .ToListAsync(cancellationToken);

        if (nombresDesdeCuotas.Count > 0)
        {
            var dict = nombresDesdeCuotas.ToDictionary(x => x.IdProducto!.Value, x => x.CmpProducto!);
            return string.Join(", ", ids.Select(id => dict.TryGetValue(id, out var n) ? n : id.ToString()));
        }

        // Prioridad 3: MetricaVentaEjecutivo (Ventas y Desempeño)
        var nombresDesdeMetricas = await context.MetricasVentasEjecutivo
            .AsNoTracking()
            .Where(m => m.IdProducto != null && m.NombreProducto != null && ids.Contains(m.IdProducto.Value))
            .Select(m => new { m.IdProducto, m.NombreProducto })
            .Distinct()
            .ToListAsync(cancellationToken);

        if (nombresDesdeMetricas.Count > 0)
        {
            var dict = nombresDesdeMetricas.ToDictionary(x => x.IdProducto!.Value, x => x.NombreProducto!);
            return string.Join(", ", ids.Select(id => dict.TryGetValue(id, out var n) ? n : id.ToString()));
        }

        return productosValor;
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
