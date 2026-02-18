using AutoMapper;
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
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de digitalización usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class DigitalizacionRepositorio : IDigitalizacionRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly IMapper _mapper;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y mapper.
    /// </summary>
    public DigitalizacionRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <summary>
    /// Consulta digitalizaciones con los filtros especificados y paginación.
    /// </summary>
    public async Task<(List<ReporteDigitalizacionItemDto> Datos, int TotalRegistros)> ConsultarDigitalizacionAsync(
        ReporteDigitalizacionConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var filtros = CrearFiltrosConfig(request);
        var query = AplicarFiltrosDigitalizacion(context, filtros);

        // Optimización: Usar helper centralizado para COUNT optimizado
        var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

        var resultados = await query
            .OrderByDescending(dd => dd.FechaDigitalizacion)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        var datos = _mapper.Map<List<ReporteDigitalizacionItemDto>>(resultados);

        return (datos, totalRegistros);
    }

    /// <summary>
    /// Consulta todas las digitalizaciones que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    public async Task<List<ReporteDigitalizacionItemDto>> ConsultarDigitalizacionParaExportarAsync(
        ReporteDigitalizacionExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var filtros = CrearFiltrosConfig(request);
        var query = AplicarFiltrosDigitalizacion(context, filtros);

        var resultados = await query
            .OrderByDescending(dd => dd.FechaDigitalizacion)
            .ToListAsync(cancellationToken);

        var datos = _mapper.Map<List<ReporteDigitalizacionItemDto>>(resultados);

        return datos;
    }

    /// <summary>
    /// Configuración de filtros para el reporte de digitalización
    /// </summary>
    private sealed class FiltrosDigitalizacionConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string FechaHastaStr { get; set; } = string.Empty;
        public List<string>? Productos { get; set; }
        public List<string>? Planes { get; set; }
        public List<string>? Sponsors { get; set; }
        public string? Estado { get; set; }
        public string? IdentificacionTitular { get; set; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
    }

    /// <summary>
    /// Crea la configuración de filtros desde un request de consulta
    /// </summary>
    private static FiltrosDigitalizacionConfig CrearFiltrosConfig(ReporteDigitalizacionConsultaRequest request)
    {
        return new FiltrosDigitalizacionConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            Productos = request.Productos,
            Planes = request.Planes,
            Sponsors = request.Sponsors,
            Estado = request.Estado,
            IdentificacionTitular = request.IdentificacionTitular,
            FiltrosDinamicos = request.FiltrosDinamicos
        };
    }

    /// <summary>
    /// Crea la configuración de filtros desde un request de exportación
    /// </summary>
    private static FiltrosDigitalizacionConfig CrearFiltrosConfig(ReporteDigitalizacionExportarRequest request)
    {
        return new FiltrosDigitalizacionConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            Productos = request.Productos,
            Planes = request.Planes,
            Sponsors = request.Sponsors,
            Estado = request.Estado,
            IdentificacionTitular = request.IdentificacionTitular,
            FiltrosDinamicos = request.FiltrosDinamicos
        };
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de digitalización.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltrosDigitalizacion(
        ReportesDbContext context,
        FiltrosDigitalizacionConfig filtros)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(filtros.FechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(filtros.FechaDesdeStr) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        }

        var fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var query = context.DetalleDigitalizaciones.AsNoTracking().AsQueryable();
        query = AplicarFiltroFechaDigitalizacion(query, fechaDesde, fechaHasta);
        query = AplicarFiltroProductosDigitalizacion(query, filtros.Productos);
        query = AplicarFiltroPlanesDigitalizacion(query, filtros.Planes);
        query = AplicarFiltroSponsorsDigitalizacion(query, filtros.Sponsors);
        query = AplicarFiltroEstadoDigitalizacion(query, filtros.Estado);
        query = AplicarFiltroIdentificacionTitularDigitalizacion(query, filtros.IdentificacionTitular);
        query = AplicarFiltrosDinamicosDigitalizacion(query, filtros.FiltrosDinamicos);

        return query;
    }

    /// <summary>
    /// Aplica filtro por rango de fechas (FechaDigitalizacion entre fechaDesde y fechaHasta).
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroFechaDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        
        if (fechaDesde.HasValue)
        {
            return query.Where(dd => dd.FechaDigitalizacion >= fechaDesde.Value && dd.FechaDigitalizacion < fechaHastaExclusiva);
        }
        else
        {
            return query.Where(dd => dd.FechaDigitalizacion < fechaHastaExclusiva);
        }
    }

    /// <summary>
    /// Filtra por IDs de producto; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroProductosDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        List<string>? productos)
    {
        var idsValidos = ParsearIdsInt(productos);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dd => dd.IdProducto != null && idsValidos.Contains(dd.IdProducto.Value));
    }

    /// <summary>
    /// Filtra por IDs de plan; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroPlanesDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        List<string>? planes)
    {
        var idsValidos = ParsearIdsInt(planes);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dd => dd.IdPlan != null && idsValidos.Contains(dd.IdPlan.Value));
    }

    /// <summary>
    /// Filtra por IDs de sponsor; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroSponsorsDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        List<string>? sponsors)
    {
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dd => dd.IdSponsor != null && idsValidos.Contains(dd.IdSponsor.Value));
    }

    /// <summary>
    /// Filtra por estado; si es null o vacío no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroEstadoDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado))
            return query;
        return query.Where(dd => dd.Estado != null && dd.Estado == estado);
    }

    /// <summary>
    /// Filtra por identificación del titular; si es null o vacío no aplica filtro (búsqueda exacta).
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroIdentificacionTitularDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        string? identificacionTitular)
    {
        if (string.IsNullOrWhiteSpace(identificacionTitular))
            return query;
        return query.Where(dd => dd.IdentificacionTitular != null && dd.IdentificacionTitular == identificacionTitular);
    }

    /// <summary>
    /// Parsea una lista de strings a enteros; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        return ParsearIds<int>(valores, int.TryParse);
    }

    /// <summary>
    /// Parsea una lista de strings a short; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        return ParsearIds<short>(valores, short.TryParse);
    }

    /// <summary>
    /// Método genérico para parsear una lista de strings a un tipo numérico usando un TryParse específico
    /// </summary>
    private static List<T> ParsearIds<T>(List<string>? valores, TryParseDelegate<T> tryParse) where T : struct
    {
        if (valores == null || valores.Count == 0)
            return new List<T>();

        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => tryParse(v, out var result) ? result : (T?)null)
            .Where(v => v.HasValue)
            .Select(v => v!.Value)
            .ToList();
    }

    /// <summary>
    /// Delegate para métodos TryParse
    /// </summary>
    private delegate bool TryParseDelegate<T>(string value, out T result) where T : struct;

    /// <summary>
    /// Aplica filtros dinámicos de zonificación sobre ID_JSON (patrón LIKE por cada clave del diccionario).
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltrosDinamicosDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                query = query.Where(dd => dd.IdJson != null && EF.Functions.Like(dd.IdJson, pattern));
            }
        }

        return query;
    }
}
