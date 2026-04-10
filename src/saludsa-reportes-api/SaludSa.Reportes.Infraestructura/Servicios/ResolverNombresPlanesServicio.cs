using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;
 
/// <summary>
/// Implementación que resuelve IDs de planes a nombres consultando Fabric.
/// Soporta IdPlanProducto (CuotasCobradas, DimProductos, MetricaVentaEjecutivo) e IdPlan (DetalleVenta, DetalleDigitalizacion).
/// </summary>
public sealed class ResolverNombresPlanesServicio : IResolverNombresPlanesServicio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio con la factoría de contexto de Fabric y el logger EventGrid.
    /// </summary>
    /// <param name="dbContextFactory">Factoría para crear el DbContext de reportes.</param>
    /// <param name="loggerEventGrid">Logger para EventGrid (registro de excepciones).</param>
    public ResolverNombresPlanesServicio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }
 
    /// <inheritdoc />
    public async Task<string?> ResolverNombresPlanesAsync(
        string? planesValor,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(planesValor) || EsTodos(planesValor))
        {
            return planesValor;
        }
 
        var partes = ParsearPartesPlanes(planesValor);
        var idsAResolver = partes.Where(p => p.EsId).Select(p => p.Id!.Value).Distinct().ToList();
        if (idsAResolver.Count == 0)
        {
            return planesValor;
        }
 
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var dict = await ObtenerDiccionarioNombresAsync(context, idsAResolver, cancellationToken);
        if (dict.Count == 0)
        {
            return planesValor;
        }
 
        var resultado = partes
            .Select(p => p.EsId && p.Id.HasValue && dict.TryGetValue(p.Id.Value, out var n) ? n : p.ValorOriginal)
            .ToList();
        return string.Join(", ", resultado);
    }
 
    /// <summary>
    /// Obtiene un diccionario ID->Nombre consultando todas las fuentes (IdPlanProducto e IdPlan).
    /// </summary>
    /// <param name="context">Contexto de base de datos.</param>
    /// <param name="ids">IDs de planes a resolver.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Diccionario con los nombres resueltos.</returns>
    private async Task<Dictionary<int, string>> ObtenerDiccionarioNombresAsync(
        ReportesDbContext context,
        List<int> ids,
        CancellationToken cancellationToken)
    {
        var dict = new Dictionary<int, string>();

        await AgregarNombresDesdeHechosCancelacionesAsync(context, ids, dict, cancellationToken);
        await AgregarNombresDesdeCuotasCobradasAsync(context, ids, dict, cancellationToken);
        await AgregarNombresDesdeDimProductosSiDisponibleAsync(context, ids, dict, cancellationToken);
        await AgregarNombresDesdeMetricasVentasAsync(context, ids, dict, cancellationToken);
        await AgregarNombresDesdeDetalleVentasAsync(context, ids, dict, cancellationToken);
        await AgregarNombresDesdeDetalleDigitalizacionAsync(context, ids, dict, cancellationToken);
        await AgregarNombresDesdeAlertasAsync(context, ids, dict, cancellationToken);
 
        return dict;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, string>> ObtenerNombresPlanesPorIdAsync(
        IReadOnlyList<int> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids == null || ids.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        var listIds = ids.Distinct().ToList();
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var dict = await ObtenerDiccionarioNombresAsync(context, listIds, cancellationToken);
        return dict;
    }

    /// <summary>
    /// Agrega nombres desde HechosCancelaciones (IdPlanProducto / CmpPlanProducto).
    /// Permite completar la columna PLAN cuando viene vacía en el reporte de cancelaciones.
    /// </summary>
    private async Task AgregarNombresDesdeHechosCancelacionesAsync(
        ReportesDbContext context,
        List<int> ids,
        Dictionary<int, string> dict,
        CancellationToken cancellationToken)
    {
        try
        {
            var registros = await context.HechosCancelaciones
                .AsNoTracking()
                .Where(c => c.IdPlanProducto != null && c.CmpPlanProducto != null && ids.Contains(c.IdPlanProducto.Value))
                .Select(c => new { c.IdPlanProducto, c.CmpPlanProducto })
                .Distinct()
                .ToListAsync(cancellationToken);
            foreach (var r in registros)
            {
                if (r.IdPlanProducto.HasValue && !string.IsNullOrWhiteSpace(r.CmpPlanProducto) && !dict.ContainsKey(r.IdPlanProducto.Value))
                {
                    dict[r.IdPlanProducto.Value] = r.CmpPlanProducto;
                }
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar nombres desde HechosCancelaciones", ex);
        }
    }

    private async Task AgregarNombresDesdeCuotasCobradasAsync(
        ReportesDbContext context,
        List<int> ids,
        Dictionary<int, string> dict,
        CancellationToken cancellationToken)
    {
        try
        {
            var registros = await context.CuotasCobradas
                .AsNoTracking()
                .Where(c => c.IdPlanProducto != null && c.Plan != null && ids.Contains(c.IdPlanProducto.Value))
                .Select(c => new { c.IdPlanProducto, c.Plan })
                .Distinct()
                .ToListAsync(cancellationToken);
            foreach (var r in registros)
            {
                if (r.IdPlanProducto.HasValue && r.Plan != null && !dict.ContainsKey(r.IdPlanProducto.Value))
                    dict[r.IdPlanProducto.Value] = r.Plan;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar nombres desde CuotasCobradas", ex);
        }
    }

    /// <summary>
    /// Agrega nombres desde DimProductos si la tabla tiene columnas IdPlanProducto/PlanProducto.
    /// Si sl_rp_dim_producto no las tiene, se omite sin error (usa otras fuentes).
    /// </summary>
    /// <param name="context">Contexto de base de datos.</param>
    /// <param name="ids">IDs de planes a resolver.</param>
    /// <param name="dict">Diccionario donde agregar nombres.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    private async Task AgregarNombresDesdeDimProductosSiDisponibleAsync(
        ReportesDbContext context,
        List<int> ids,
        Dictionary<int, string> dict,
        CancellationToken cancellationToken)
    {
        try
        {
            await AgregarNombresDesdeDimProductosAsync(context, ids, dict, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar nombres desde DimProductos (tabla sl_rp_dim_producto no disponible o sin columnas IdPlanProducto/PlanProducto)", ex);
        }
    }

    private static async Task AgregarNombresDesdeDimProductosAsync(
        ReportesDbContext context,
        List<int> ids,
        Dictionary<int, string> dict,
        CancellationToken cancellationToken)
    {
        var registros = await context.DimProductos
            .AsNoTracking()
            .Where(p => p.IdPlanProducto != null && p.PlanProducto != null && ids.Contains(p.IdPlanProducto.Value))
            .Select(p => new { p.IdPlanProducto, p.PlanProducto })
            .Distinct()
            .ToListAsync(cancellationToken);
        foreach (var r in registros)
        {
            if (r.IdPlanProducto.HasValue && r.PlanProducto != null && !dict.ContainsKey(r.IdPlanProducto.Value))
                dict[r.IdPlanProducto.Value] = r.PlanProducto;
        }
    }

    private async Task AgregarNombresDesdeMetricasVentasAsync(
        ReportesDbContext context,
        List<int> ids,
        Dictionary<int, string> dict,
        CancellationToken cancellationToken)
    {
        try
        {
            var registros = await context.MetricasVentasEjecutivo
                .AsNoTracking()
                .Where(m => m.IdPlanProducto != null && m.Plan != null && ids.Contains(m.IdPlanProducto.Value))
                .Select(m => new { m.IdPlanProducto, m.Plan })
                .Distinct()
                .ToListAsync(cancellationToken);
            foreach (var r in registros)
            {
                if (r.IdPlanProducto.HasValue && r.Plan != null && !dict.ContainsKey(r.IdPlanProducto.Value))
                    dict[r.IdPlanProducto.Value] = r.Plan;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar nombres desde MetricasVentas", ex);
        }
    }

    private async Task AgregarNombresDesdeDetalleVentasAsync(
        ReportesDbContext context,
        List<int> ids,
        Dictionary<int, string> dict,
        CancellationToken cancellationToken)
    {
        try
        {
            var registros = await context.DetalleVentas
                .AsNoTracking()
                .Where(d => d.IdPlan != null && d.Plan != null && ids.Contains(d.IdPlan.Value))
                .Select(d => new { d.IdPlan, d.Plan })
                .Distinct()
                .ToListAsync(cancellationToken);
            foreach (var r in registros)
            {
                if (r.IdPlan.HasValue && r.Plan != null && !dict.ContainsKey(r.IdPlan.Value))
                    dict[r.IdPlan.Value] = r.Plan;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar nombres desde DetalleVentas", ex);
        }
    }

    private async Task AgregarNombresDesdeDetalleDigitalizacionAsync(
        ReportesDbContext context,
        List<int> ids,
        Dictionary<int, string> dict,
        CancellationToken cancellationToken)
    {
        try
        {
            var registros = await context.DetalleDigitalizaciones
                .AsNoTracking()
                .Where(d => d.IdPlan != null && d.Plan != null && ids.Contains(d.IdPlan.Value))
                .Select(d => new { d.IdPlan, d.Plan })
                .Distinct()
                .ToListAsync(cancellationToken);
            foreach (var r in registros)
            {
                if (r.IdPlan.HasValue && r.Plan != null && !dict.ContainsKey(r.IdPlan.Value))
                    dict[r.IdPlan.Value] = r.Plan;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar nombres desde DetalleDigitalizacion", ex);
        }
    }

    private async Task AgregarNombresDesdeAlertasAsync(
        ReportesDbContext context,
        List<int> ids,
        Dictionary<int, string> dict,
        CancellationToken cancellationToken)
    {
        try
        {
            await AgregarNombresDesdeQueryAsync(
                context.AlertasVentasRepetidas
                    .AsNoTracking()
                    .Where(a => a.IdPlan != null && a.Plan != null && ids.Contains(a.IdPlan.Value))
                    .Select(a => new { a.IdPlan, a.Plan }),
                dict, r => r.IdPlan, r => r.Plan, cancellationToken);
            await AgregarNombresDesdeQueryAsync(
                context.AlertasCancelacionesCuota01
                    .AsNoTracking()
                    .Where(a => a.IdPlan != null && a.Plan != null && ids.Contains(a.IdPlan.Value))
                    .Select(a => new { a.IdPlan, a.Plan }),
                dict, r => r.IdPlan, r => r.Plan, cancellationToken);
            await AgregarNombresDesdeQueryAsync(
                context.AlertasCancelacionesAsesor
                    .AsNoTracking()
                    .Where(a => a.IdPlan != null && a.Plan != null && ids.Contains(a.IdPlan.Value))
                    .Select(a => new { a.IdPlan, a.Plan }),
                dict, r => r.IdPlan, r => r.Plan, cancellationToken);
            await AgregarNombresDesdeQueryAsync(
                context.AlertasDevoluciones
                    .AsNoTracking()
                    .Where(a => a.IdPlan != null && a.Plan != null && ids.Contains(a.IdPlan.Value))
                    .Select(a => new { a.IdPlan, a.Plan }),
                dict, r => r.IdPlan, r => r.Plan, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar nombres desde Alertas", ex);
        }
    }

    private static async Task AgregarNombresDesdeQueryAsync<T>(
        IQueryable<T> query,
        Dictionary<int, string> dict,
        Func<T, int?> selectorId,
        Func<T, string?> selectorNombre,
        CancellationToken cancellationToken)
    {
        var registros = await query.Distinct().ToListAsync(cancellationToken);
        foreach (var r in registros)
        {
            var id = selectorId(r);
            var nombre = selectorNombre(r);
            if (id.HasValue && !string.IsNullOrEmpty(nombre) && !dict.ContainsKey(id.Value))
                dict[id.Value] = nombre;
        }
    }
 
    private static bool EsTodos(string valor)
    {
        return valor.Trim().Equals("Todos", StringComparison.OrdinalIgnoreCase);
    }
 
    /// <summary>
    /// Parsea el valor en partes, permitiendo mezcla de IDs numéricos y nombres ya resueltos.
    /// </summary>
    private static List<(string ValorOriginal, bool EsId, int? Id)> ParsearPartesPlanes(string valor)
    {
        var resultado = new List<(string, bool, int?)>();
        foreach (var part in valor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var trimmed = part.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;
 
            if (int.TryParse(trimmed, out var id) && id > 0)
            {
                resultado.Add((trimmed, true, id));
            }
            else
            {
                resultado.Add((trimmed, false, null));
            }
        }
 
        return resultado;
    }
}