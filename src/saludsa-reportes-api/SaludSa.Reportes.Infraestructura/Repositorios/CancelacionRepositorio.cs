using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de cancelaciones usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class CancelacionRepositorio : ICancelacionRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;
    private readonly IResolverNombresPlanesServicio _resolverNombresPlanes;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto, logger, mapper y resolver de nombres de planes.
    /// </summary>
    public CancelacionRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper,
        IResolverNombresPlanesServicio resolverNombresPlanes)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _resolverNombresPlanes = resolverNombresPlanes ?? throw new ArgumentNullException(nameof(resolverNombresPlanes));
    }

    /// <summary>
    /// Consulta cancelaciones con los filtros especificados y paginación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, tipo, zonificación, etc.)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros que coinciden con los filtros</returns>
    public async Task<(List<ReporteCancelacionesItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesAsync(
        ReporteCancelacionesConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var filtros = new FiltrosCancelacionesConfig
            {
                FechaDesdeStr = request.FechaDesde,
                FechaHastaStr = request.FechaHasta,
                GruposProducto = request.GruposProducto,
                Productos = request.Productos,
                Planes = request.Planes,
                Sponsors = request.Sponsors,
                Vendedores = request.Vendedores,
                TipoCancelacion = request.TipoCancelacion,
                TipoReporte = request.TipoReporte,
                FiltrosDinamicos = request.FiltrosDinamicos
            };
            var query = AplicarFiltrosCancelaciones(context, filtros);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(c => c.FechaRegistro)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            await EnriquecerPlanDesdeCuotasCobradasAsync(context, resultados, cancellationToken);

            var datos = _mapper.Map<List<ReporteCancelacionesItemDto>>(resultados);
            await CompletarPlanCuandoVacioAsync(datos, cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar cancelaciones",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Consulta todas las cancelaciones que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, tipo, zonificación, etc.)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems para exportar</returns>
    public async Task<List<ReporteCancelacionesItemDto>> ConsultarCancelacionesParaExportarAsync(
        ReporteCancelacionesExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var filtros = new FiltrosCancelacionesConfig
            {
                FechaDesdeStr = request.FechaDesde,
                FechaHastaStr = request.FechaHasta,
                GruposProducto = request.GruposProducto,
                Productos = request.Productos,
                Planes = request.Planes,
                Sponsors = request.Sponsors,
                Vendedores = request.Vendedores,
                TipoCancelacion = request.TipoCancelacion,
                TipoReporte = request.TipoReporte,
                FiltrosDinamicos = request.FiltrosDinamicos
            };
            var query = AplicarFiltrosCancelaciones(context, filtros);

            var resultados = await query
                .OrderByDescending(c => c.FechaRegistro)
                .ToListAsync(cancellationToken);

            await EnriquecerPlanDesdeCuotasCobradasAsync(context, resultados, cancellationToken);

            var datos = _mapper.Map<List<ReporteCancelacionesItemDto>>(resultados);
            await CompletarPlanCuandoVacioAsync(datos, cancellationToken);

            return datos;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar cancelaciones para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Completa CmpPlanProducto cuando viene vacío resolviendo el nombre desde IdPlanProducto
    /// (tablas HechosCancelaciones, CuotasCobradas, DimProductos, etc.).
    /// </summary>
    private async Task CompletarPlanCuandoVacioAsync(
        List<ReporteCancelacionesItemDto> datos,
        CancellationToken cancellationToken)
    {
        if (datos == null || datos.Count == 0)
        {
            return;
        }

        var idsAResolver = datos
            .Where(d => string.IsNullOrWhiteSpace(d.CmpPlanProducto) && d.IdPlanProducto.HasValue)
            .Select(d => d.IdPlanProducto!.Value)
            .Distinct()
            .ToList();

        if (idsAResolver.Count == 0)
        {
            return;
        }

        var dictNombres = await _resolverNombresPlanes.ObtenerNombresPlanesPorIdAsync(idsAResolver, cancellationToken);

        foreach (var item in datos)
        {
            if (string.IsNullOrWhiteSpace(item.CmpPlanProducto) && item.IdPlanProducto.HasValue &&
                dictNombres.TryGetValue(item.IdPlanProducto.Value, out var nombre))
            {
                item.CmpPlanProducto = nombre;
            }
        }
    }

    /// <summary>
    /// Configuración de filtros para cancelaciones
    /// </summary>
    private sealed class FiltrosCancelacionesConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string FechaHastaStr { get; set; } = string.Empty;
        public List<string>? GruposProducto { get; set; }
        public List<string>? Productos { get; set; }
        public List<string>? Planes { get; set; }
        public List<string>? Sponsors { get; set; }
        public List<string>? Vendedores { get; set; }
        public int? TipoCancelacion { get; set; }
        public TipoReporteCancelaciones? TipoReporte { get; set; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
    }

    private const string EstadoRetenidoNormalizado = "RETENIDO";

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de cancelaciones.
    /// Esto evita la duplicación de código entre la consulta paginada y la de exportación.
    /// 
    /// REGLA: Si algún campo de filtro llega en null, ese filtro NO se aplica.
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltrosCancelaciones(
        ReportesDbContext context,
        FiltrosCancelacionesConfig filtros)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(filtros.FechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(filtros.FechaDesdeStr)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        }

        var fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var query = context.HechosCancelaciones.AsNoTracking().AsQueryable();
        query = AplicarFiltroFecha(query, fechaDesde, fechaHasta);
        query = AplicarFiltroTipoCancelacion(query, filtros.TipoCancelacion);
        query = AplicarFiltroTipoReporte(query, filtros.TipoReporte);
        query = AplicarFiltroGruposProducto(query, filtros.GruposProducto);
        query = AplicarFiltroProductos(query, filtros.Productos);
        query = AplicarFiltroPlanes(query, filtros.Planes);
        query = AplicarFiltroSponsors(query, filtros.Sponsors);
        query = AplicarFiltroVendedores(query, filtros.Vendedores);
        query = AplicarFiltrosDinamicos(query, filtros.FiltrosDinamicos);

        return query;
    }

    /// <summary>
    /// Aplica filtro por rango de fechas (FechaRegistro entre fechaDesde y fechaHasta).
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltroFecha(
        IQueryable<HechoCancelacion> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        
        // Si FechaDesde viene, aplicar filtro completo. Si no, solo filtrar por FechaHasta
        if (fechaDesde.HasValue)
        {
            return query.Where(c => c.FechaRegistro >= fechaDesde.Value && c.FechaRegistro < fechaHastaExclusiva);
        }
        else
        {
            return query.Where(c => c.FechaRegistro < fechaHastaExclusiva);
        }
    }

    /// <summary>
    /// Filtra por ID_TIPO_CANCELACION (1, 2 o null = no filtrar).
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltroTipoCancelacion(
        IQueryable<HechoCancelacion> query,
        int? tipoCancelacion)
    {
        if (tipoCancelacion.HasValue)
        {
            return query.Where(c => c.IdTipoCancelacion == tipoCancelacion.Value);
        }
        return query;
    }

    /// <summary>
    /// Filtra por campo ESTADO (normalizado Trim + Mayúsculas): Consolidado = todos, Retenido = solo RETENIDO, Cancelado = todos excepto RETENIDO.
    /// Usa ToUpper() para comparación case-insensitive que EF Core puede traducir a SQL Server.
    /// Nota: Se compara sin Trim() en la consulta SQL para evitar problemas de traducción. Si el campo tiene espacios,
    /// estos se manejan en la normalización de datos o en el procesamiento posterior.
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltroTipoReporte(
        IQueryable<HechoCancelacion> query,
        TipoReporteCancelaciones? tipoReporte)
    {
        if (!tipoReporte.HasValue)
            return query;

        // Normalizar el estado retenido a mayúsculas para comparación case-insensitive
        var estadoRetenidoUpper = EstadoRetenidoNormalizado.ToUpper();
        
        return tipoReporte.Value switch
        {
            TipoReporteCancelaciones.Consolidado => query,
#pragma warning disable CA1862 // Use the 'StringComparison' method overloads to perform case-insensitive string comparisons
            // Se mantiene ToUpper() porque Entity Framework Core no puede traducir string.Equals con StringComparison a SQL,
            // lo que causaría que la consulta falle al ejecutarse contra la base de datos.
            TipoReporteCancelaciones.Retenido => query.Where(c => c.Estado != null &&
                c.Estado.ToUpper() == estadoRetenidoUpper),
            TipoReporteCancelaciones.Cancelado => query.Where(c => c.Estado == null ||
                c.Estado.ToUpper() != estadoRetenidoUpper),
#pragma warning restore CA1862
            _ => query
        };
    }

    /// <summary>
    /// Filtra por IDs de grupo de producto; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltroGruposProducto(
        IQueryable<HechoCancelacion> query,
        List<string>? gruposProducto)
    {
        var idsValidos = ParsearIdsShort(gruposProducto);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(c => c.IdGrupoProducto != null && idsValidos.Contains(c.IdGrupoProducto.Value));
    }

    /// <summary>
    /// Filtra por IDs de producto; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltroProductos(
        IQueryable<HechoCancelacion> query,
        List<string>? productos)
    {
        var idsValidos = ParsearIdsInt(productos);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(c => c.IdProducto != null && idsValidos.Contains(c.IdProducto.Value));
    }

    /// <summary>
    /// Filtra por IDs de plan; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltroPlanes(
        IQueryable<HechoCancelacion> query,
        List<string>? planes)
    {
        var idsValidos = ParsearIdsInt(planes);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(c => c.IdPlanProducto != null && idsValidos.Contains(c.IdPlanProducto.Value));
    }

    /// <summary>
    /// Filtra por IDs de sponsor; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltroSponsors(
        IQueryable<HechoCancelacion> query,
        List<string>? sponsors)
    {
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(c => c.IdSponsor != null && idsValidos.Contains(c.IdSponsor.Value));
    }

    /// <summary>
    /// Filtra por IDs de vendedor; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltroVendedores(
        IQueryable<HechoCancelacion> query,
        List<string>? vendedores)
    {
        var idsValidos = ParsearIdsShort(vendedores);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(c => c.IdVendedor != null && idsValidos.Contains(c.IdVendedor.Value));
    }

    /// <summary>
    /// Parsea una lista de strings a enteros; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();
    }

    /// <summary>
    /// Parsea una lista de strings a short; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }

    /// <summary>
    /// Aplica filtros dinámicos de zonificación sobre ID_JSON (patrón LIKE por cada clave del diccionario).
    /// </summary>
    private static IQueryable<HechoCancelacion> AplicarFiltrosDinamicos(
        IQueryable<HechoCancelacion> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, c => c.IdJson, null);
    }

    /// <summary>
    /// Completa el nombre del plan (CmpPlanProducto) desde la tabla sl_rp_cuotas_cobradas cuando viene vacío en hechos.
    /// </summary>
    private static async Task EnriquecerPlanDesdeCuotasCobradasAsync(
        ReportesDbContext context,
        List<HechoCancelacion> hechos,
        CancellationToken cancellationToken)
    {
        var idsPlan = hechos
            .Where(h => h.IdPlanProducto.HasValue && string.IsNullOrWhiteSpace(h.CmpPlanProducto))
            .Select(h => h.IdPlanProducto!.Value)
            .Distinct()
            .ToList();

        if (idsPlan.Count == 0)
            return;

        var planesPorId = await context.CuotasCobradas
            .AsNoTracking()
            .Where(c => c.IdPlanProducto != null && idsPlan.Contains(c.IdPlanProducto.Value) && c.Plan != null)
            .GroupBy(c => c.IdPlanProducto!.Value)
            .Select(g => new { IdPlanProducto = g.Key, Plan = g.First().Plan })
            .ToListAsync(cancellationToken);

        var dict = planesPorId.Where(x => x.Plan != null).ToDictionary(x => x.IdPlanProducto, x => x.Plan!);

        foreach (var h in hechos)
        {
            if (string.IsNullOrWhiteSpace(h.CmpPlanProducto) && h.IdPlanProducto.HasValue &&
                dict.TryGetValue(h.IdPlanProducto.Value, out var plan))
            {
                h.CmpPlanProducto = plan;
            }
        }
    }
}

