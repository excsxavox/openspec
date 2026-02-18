using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que resuelve IDs de grupos de producto a nombres consultando Fabric (CuotasCobradas/DetalleVentas).
/// </summary>
public sealed class ResolverNombresGruposProductoServicio : IResolverNombresGruposProductoServicio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;

    /// <summary>
    /// Inicializa el servicio con la factoría de contexto de Fabric.
    /// </summary>
    public ResolverNombresGruposProductoServicio(IFabricDbContextFactory<ReportesDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
    }

    /// <inheritdoc />
    public async Task<string?> ResolverNombresGruposProductoAsync(
        string? grupoProductosValor,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(grupoProductosValor) || EsTodos(grupoProductosValor))
        {
            return grupoProductosValor;
        }

        var ids = ParsearIdsGruposProducto(grupoProductosValor);
        if (ids.Count == 0)
        {
            return grupoProductosValor;
        }

        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Intentar desde CuotasCobradas (tiene CmpNombreGrupoProducto)
        var nombresDesdeCuotas = await context.CuotasCobradas
            .AsNoTracking()
            .Where(c => c.IdGrupoProducto != null && c.CmpNombreGrupoProducto != null && ids.Contains(c.IdGrupoProducto.Value))
            .Select(c => new { c.IdGrupoProducto, c.CmpNombreGrupoProducto })
            .Distinct()
            .ToListAsync(cancellationToken);

        if (nombresDesdeCuotas.Count > 0)
        {
            var dict = nombresDesdeCuotas.ToDictionary(x => x.IdGrupoProducto!.Value, x => x.CmpNombreGrupoProducto!);
            return string.Join(", ", ids.Select(id => dict.TryGetValue(id, out var n) ? n : id.ToString()));
        }

        // Fallback: DetalleVentas (tiene GrupoProducto)
        var nombresDesdeVentas = await context.DetalleVentas
            .AsNoTracking()
            .Where(d => d.IdGrupoProducto != null && d.GrupoProducto != null && ids.Contains(d.IdGrupoProducto.Value))
            .Select(d => new { d.IdGrupoProducto, d.GrupoProducto })
            .Distinct()
            .ToListAsync(cancellationToken);

        if (nombresDesdeVentas.Count > 0)
        {
            var dict = nombresDesdeVentas.ToDictionary(x => x.IdGrupoProducto!.Value, x => x.GrupoProducto!);
            return string.Join(", ", ids.Select(id => dict.TryGetValue(id, out var n) ? n : id.ToString()));
        }

        return grupoProductosValor;
    }

    private static bool EsTodos(string valor)
    {
        return valor.Trim().Equals("Todos", StringComparison.OrdinalIgnoreCase);
    }

    private static List<short> ParsearIdsGruposProducto(string valor)
    {
        var ids = new List<short>();
        foreach (var part in valor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (short.TryParse(part, out var id) && id > 0)
            {
                ids.Add(id);
            }
            else
            {
                return new List<short>();
            }
        }
        return ids;
    }
}
