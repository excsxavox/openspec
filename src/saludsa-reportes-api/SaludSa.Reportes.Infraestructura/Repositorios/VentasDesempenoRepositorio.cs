using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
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
/// Implementación del repositorio de ventas y desempeño usando Entity Framework Core con Microsoft Fabric
/// Usa la tabla/vista pre-agregada sl_rp_metricas_ventas_ejecutivo que contiene todas las métricas pre-calculadas
/// </summary>
public class VentasDesempenoRepositorio : IVentasDesempenoRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Tipo intermedio para proyección de métricas agregadas
    /// </summary>
    private sealed class MetricaAgregadaProyeccion
    {
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public string? CargoVendedor { get; set; }
        public string? DescripcionJson { get; set; }
        public long Vendidos { get; set; }
        public long Cobrados { get; set; }
        public long NoCobrados { get; set; }
        public long Anulados { get; set; }
        public long CobrosPeriodosAnteriores { get; set; }
    }

    public VentasDesempenoRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ReporteVentasDesempenoFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sponsors = new List<SponsorFiltroDto>();
            var tiposProducto = new List<TipoProductoFiltroDto>();
            var productos = new List<ProductoFiltroDto>();
            var planes = new List<PlanFiltroDto>();

            return new ReporteVentasDesempenoFiltrosDto(
                Sponsors: sponsors,
                TiposProducto: tiposProducto,
                Productos: productos,
                Planes: planes
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener filtros",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new InvalidOperationException("Error al obtener filtros de ventas y desempeño. Ver excepción interna para más detalles.", ex);
        }
    }

    public async Task<(List<ReporteVentasDesempenoItemDto> Datos, int TotalRegistros)> ConsultarVentasDesempenoAsync(
        ReporteVentasDesempenoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            return await ConsultarMetricasVentasEjecutivoAsync(
                context,
                request,
                pagina,
                tamanoPagina,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas y desempeño",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new InvalidOperationException("Error al consultar ventas y desempeño. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Consulta usando la tabla/vista pre-agregada sl_rp_metricas_ventas_ejecutivo
    /// Esta tabla tiene todas las métricas pre-calculadas, incluyendo COBROS_PERIODOS_ANTERIORES
    /// </summary>
    private static async Task<(List<ReporteVentasDesempenoItemDto> Datos, int TotalRegistros)> ConsultarMetricasVentasEjecutivoAsync(
        ReportesDbContext context,
        ReporteVentasDesempenoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var (fechaDesde, fechaHastaExclusiva) = ValidarYConvertirFechas(request);
        var query = ConstruirQueryConFiltros(context, request, fechaDesde, fechaHastaExclusiva);
        var totalRegistros = await ObtenerTotalRegistrosAsync(query, cancellationToken);
        var resultadosAgregados = await ObtenerResultadosPaginadosAsync(query, pagina, tamanoPagina, cancellationToken);
        var resultados = MapearResultadosADtos(resultadosAgregados);

        return (resultados, totalRegistros);
    }

    private static (DateTime? FechaDesde, DateTime FechaHastaExclusiva) ValidarYConvertirFechas(ReporteVentasDesempenoConsultaRequest request)
    {
        var (fechaDesde, fechaHastaExclusiva) = ObtenerFechasConsulta(request);

        var query = ConstruirQueryBaseMetricas(context, fechaDesde, fechaHastaExclusiva);
        query = AplicarTodosLosFiltrosMetricas(query, request);

        return query;
    }

    private static async Task<int> ObtenerTotalRegistrosAsync(
        IQueryable<MetricaVentaEjecutivo> query,
        CancellationToken cancellationToken)
    {
        var queryParaContar = query
            .GroupBy(mv => new
            {
                mv.IdentificacionVendedor,
                mv.NombreVendedor,
                mv.CargoVendedor,
                IdJson = mv.IdJson ?? string.Empty
            });
        
        var totalRegistros = await queryParaContar.CountOptimizadoAsync(cancellationToken);

        // OPTIMIZACIÓN: Agrupar, ordenar y paginar en SQL (solo traer los datos necesarios)
        var queryAgrupada = AgruparMetricas(query);
        var queryFinal = queryAgrupada
            .OrderBy(r => r.NombreVendedor ?? string.Empty) // Ordenar en SQL
            .Skip((pagina - 1) * tamanoPagina) // Paginar en SQL
            .Take(tamanoPagina); // Paginar en SQL
        
        var resultadosAgregados = await queryFinal.ToListAsync(cancellationToken);

        // OPTIMIZACIÓN: Parsear DESCRIPCION_JSON y agregar campos dinámicos
        // Ya está ordenado por SQL, no es necesario ordenar nuevamente
        var resultados = resultadosAgregados
            .Select(r => CrearDtoVentasDesempeno(r))
            .ToList();
    }

    private static void AplicarCamposDinamicos(ReporteVentasDesempenoItemDto dto, string? descripcionJson)
    {
        if (string.IsNullOrWhiteSpace(descripcionJson))
        {
            return;
        }

        var camposParseados = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson, null);
        dto.CamposDinamicos = camposParseados;
        dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson, null);
        
        if (camposParseados != null)
        {
            dto.Region = camposParseados.TryGetValue("region", out var region) ? region?.ToString() : null;
            dto.Zona = camposParseados.TryGetValue("zona", out var zona) ? zona?.ToString() : null;
            dto.Sucursal = camposParseados.TryGetValue("sucursal", out var sucursal) ? sucursal?.ToString() : null;
        }
    }

    /// <summary>Timeout en segundos para la consulta de exportación (consulta puede ser pesada).</summary>
    private const int ExportacionCommandTimeoutSegundos = 180;

    public async Task<List<ReporteVentasDesempenoItemDto>> ConsultarVentasDesempenoParaExportarAsync(
        ReporteVentasDesempenoExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // La exportación trae todos los resultados; la consulta puede tardar más que el default (30 s)
            context.Database.SetCommandTimeout(TimeSpan.FromSeconds(ExportacionCommandTimeoutSegundos));

            // Convertir a request de consulta para reutilizar la lógica
            var consultaRequest = new ReporteVentasDesempenoConsultaRequest(
                FechaDesde: request.FechaDesde,
                FechaHasta: request.FechaHasta,
                Productos: request.Productos,
                Planes: request.Planes,
                Sponsors: request.Sponsors,
                Vendedores: request.Vendedores
            )
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            // OPTIMIZACIÓN: Método específico optimizado para obtener todos los resultados sin paginación
            return await ConsultarTodosLosResultadosOptimizadoAsync(
                context,
                consultaRequest,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas y desempeño para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new InvalidOperationException("Error al consultar ventas y desempeño para exportar. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Consulta optimizada para obtener TODOS los resultados sin paginación.
    /// Optimizado para exportación o visualización completa.
    /// </summary>
    private static async Task<List<ReporteVentasDesempenoItemDto>> ConsultarTodosLosResultadosOptimizadoAsync(
        ReportesDbContext context,
        ReporteVentasDesempenoConsultaRequest request,
        CancellationToken cancellationToken)
    {
        var (fechaDesde, fechaHastaExclusiva) = ObtenerFechasConsulta(request);
        var query = ConstruirQueryBaseMetricas(context, fechaDesde, fechaHastaExclusiva);
        query = AplicarTodosLosFiltrosMetricas(query, request);
        var resultadosAgregados = await AgruparYOrdenarMetricas(query, cancellationToken);
        return ProcesarResultadosMetricas(resultadosAgregados);
    }

    /// <summary>
    /// Obtiene las fechas parseadas desde el request, aplicando la lógica de inicio de día si es necesario
    /// </summary>
    private static (DateTime? fechaDesde, DateTime fechaHastaExclusiva) ObtenerFechasConsulta(
        ReporteVentasDesempenoConsultaRequest request)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            var fechaDesdeTemp = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            
            // Si la fecha no tiene hora (solo fecha), establecer a inicio del día (00:00:00)
            // Si tiene hora, mantenerla tal cual
            fechaDesde = request.FechaDesde.Trim().Length == 10 
                ? fechaDesdeTemp.Date 
                : fechaDesdeTemp;
        }

        var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        
        return (fechaDesde, fechaHastaExclusiva);
    }

    private static IQueryable<MetricaVentaEjecutivo> ConstruirQueryBaseMetricas(
        ReportesDbContext context,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva)
    {
        // Si FechaDesde viene, aplicar filtro completo. Si no, solo filtrar por FechaHasta
        if (fechaDesde.HasValue)
        {
            return context.MetricasVentasEjecutivo.AsNoTracking()
                .Where(mv => mv.FechaVigencia >= fechaDesde.Value && mv.FechaVigencia < fechaHastaExclusiva);
        }
        
        return context.MetricasVentasEjecutivo.AsNoTracking()
            .Where(mv => mv.FechaVigencia < fechaHastaExclusiva);
    }

    private static IQueryable<MetricaVentaEjecutivo> AplicarTodosLosFiltrosMetricas(
        IQueryable<MetricaVentaEjecutivo> query,
        ReporteVentasDesempenoConsultaRequest request)
    {
        query = AplicarFiltroProductosMetricas(query, request.Productos);
        query = AplicarFiltroPlanesMetricas(query, request.Planes);
        query = AplicarFiltroSponsorsMetricas(query, request.Sponsors);
        query = AplicarFiltroVendedoresMetricas(query, request.Vendedores);
        query = AplicarFiltrosDinamicosMetricas(query, request.FiltrosDinamicos);
        return query;
    }

    /// <summary>
    /// Agrupa las métricas por vendedor y calcula los totales agregados
    /// </summary>
    private static IQueryable<MetricaAgregadaProyeccion> AgruparMetricas(
        IQueryable<MetricaVentaEjecutivo> query)
    {
        return query
            .GroupBy(mv => new
            {
                mv.IdentificacionVendedor,
                mv.NombreVendedor,
                mv.CargoVendedor,
                IdJson = mv.IdJson ?? string.Empty,
                DescripcionJson = mv.DescripcionJson ?? string.Empty
            })
            .Select(g => new MetricaAgregadaProyeccion
            {
                IdentificacionVendedor = g.Key.IdentificacionVendedor,
                NombreVendedor = g.Key.NombreVendedor,
                CargoVendedor = g.Key.CargoVendedor,
                DescripcionJson = g.Key.DescripcionJson,
                Vendidos = g.Sum(mv => mv.Vendidos ?? 0L),
                Cobrados = g.Sum(mv => mv.Cobrados ?? 0L),
                NoCobrados = g.Sum(mv => mv.NoCobrados ?? 0L),
                Anulados = g.Sum(mv => mv.Anulados ?? 0L),
                CobrosPeriodosAnteriores = g.Sum(mv => mv.CobrosPeriodosAnteriores ?? 0L)
            });
    }

    /// <summary>
    /// Agrupa y ordena las métricas sin paginación (para exportación)
    /// </summary>
    private static async Task<List<MetricaAgregadaProyeccion>> AgruparYOrdenarMetricas(
        IQueryable<MetricaVentaEjecutivo> query,
        CancellationToken cancellationToken)
    {
        var queryFinal = AgruparMetricas(query)
            .OrderBy(r => r.NombreVendedor ?? string.Empty);
        
        return await queryFinal.ToListAsync(cancellationToken);
    }

    private static List<ReporteVentasDesempenoItemDto> ProcesarResultadosMetricas(List<MetricaAgregadaProyeccion> resultadosAgregados)
    {
        // Ya está ordenado por SQL, no es necesario ordenar nuevamente
        return resultadosAgregados
            .Select(r => CrearDtoVentasDesempeno(r))
            .ToList();
    }

    private static ReporteVentasDesempenoItemDto CrearDtoVentasDesempeno(MetricaAgregadaProyeccion r)
    {
        // Parsear campos dinámicos del JSON para incluirlos en la respuesta
        var camposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(r.DescripcionJson);
        
        return new ReporteVentasDesempenoItemDto
        {
            DescripcionJson = r.DescripcionJson, // Necesario para procesamiento de columnas dinámicas en Excel
            CamposDinamicos = camposDinamicos, // Campos dinámicos parseados para la respuesta JSON
            IdentificacionVendedor = r.IdentificacionVendedor ?? string.Empty,
            NombreVendedor = r.NombreVendedor ?? string.Empty,
            CargoVendedor = r.CargoVendedor ?? string.Empty,
            Vendidos = (int)r.Vendidos,
            Cobrados = (int)r.Cobrados,
            NoCobrados = (int)r.NoCobrados,
            Anulados = (int)r.Anulados,
            CobrosPeriodosAnteriores = (int)r.CobrosPeriodosAnteriores
        };
    }

    private static IQueryable<MetricaVentaEjecutivo> AplicarFiltroProductosMetricas(
        IQueryable<MetricaVentaEjecutivo> query,
        List<string>? productos)
    {
        var idsValidos = ParsearIdsInt(productos);
        if (idsValidos.Count == 0)
            return query;

        return query.Where(mv => mv.IdProducto != null && idsValidos.Contains(mv.IdProducto.Value));
    }

    private static IQueryable<MetricaVentaEjecutivo> AplicarFiltroPlanesMetricas(
        IQueryable<MetricaVentaEjecutivo> query,
        List<string>? planes)
    {
        var idsValidos = ParsearIdsInt(planes);
        if (idsValidos.Count == 0)
            return query;

        return query.Where(mv => mv.IdPlanProducto != null && idsValidos.Contains(mv.IdPlanProducto.Value));
    }

    private static IQueryable<MetricaVentaEjecutivo> AplicarFiltroSponsorsMetricas(
        IQueryable<MetricaVentaEjecutivo> query,
        List<string>? sponsors)
    {
        var sponsorIds = ParsearIdsInt(sponsors);
        if (sponsorIds.Count == 0)
        {
            return query;
        }

        return query.Where(mv => mv.IdSponsor != null && sponsorIds.Contains(mv.IdSponsor.Value));
    }

    private static IQueryable<MetricaVentaEjecutivo> AplicarFiltroVendedoresMetricas(
        IQueryable<MetricaVentaEjecutivo> query,
        List<string>? vendedores)
    {
        if (vendedores == null || vendedores.Count == 0)
            return query;

        var itemsValidos = vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
        if (itemsValidos.Count == 0)
            return query;

        return query.Where(mv => mv.IdentificacionVendedor != null && itemsValidos.Contains(mv.IdentificacionVendedor));
    }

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
    /// Aplica filtros dinámicos de zonificación sobre ID_JSON (patrón LIKE por cada clave del diccionario).
    /// Usa la misma lógica que VentaRepositorio.AplicarFiltrosDinamicosVentas para mantener consistencia.
    /// Los filtros de zonificación (region, zona, sucursal, agencia, etc.) se procesan mediante FiltrosDinamicosHelper
    /// y se aplican sobre el campo ID_JSON usando patrones LIKE de SQL Server.
    /// </summary>
    private static IQueryable<MetricaVentaEjecutivo> AplicarFiltrosDinamicosMetricas(
        IQueryable<MetricaVentaEjecutivo> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                query = query.Where(mv => mv.IdJson != null && EF.Functions.Like(mv.IdJson, pattern));
            }
        }

        return query;
    }
}

