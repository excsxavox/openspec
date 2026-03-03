using System.Text.Json;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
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
/// Implementación del repositorio de siniestros usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class SiniestrosRepositorio : ISiniestrosRepositorio
{
    private const string ClaveMensaje = "Mensaje";
    private const string MensajeErrorConsultarSiniestros = "Error al consultar siniestros";
    private const string MensajeErrorConsultarSiniestrosExportar = "Error al consultar siniestros para exportar";
    private const string MensajeErrorFechaDesdeInvalida = "El campo 'FechaDesde' no pudo ser convertido a fecha válida.";
    private const string MensajeErrorFechaHastaInvalida = "El campo 'FechaHasta' no pudo ser convertido a fecha válida.";
    private const string PatronLikeComodin = "%";
    private const int DiasAgregarParaFechaExclusiva = 1;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ILogger<SiniestrosRepositorio> _loggerConsola;
    private readonly IMapper _mapper;

    public SiniestrosRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        ILogger<SiniestrosRepositorio> loggerConsola,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _loggerConsola = loggerConsola ?? throw new ArgumentNullException(nameof(loggerConsola));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<(List<ReporteSiniestrosItemDto> Datos, int TotalRegistros)> ConsultarSiniestrosAsync(
        ReporteSiniestrosConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        return await EjecutarConsultaConPaginacionAsync(request, pagina, tamanoPagina, cancellationToken);
    }

    public async Task<List<ReporteSiniestrosItemDto>> ConsultarSiniestrosParaExportarAsync(
        ReporteSiniestrosExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutarConsultaSinPaginacionAsync(request, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la consulta con paginación
    /// </summary>
    private async Task<(List<ReporteSiniestrosItemDto> Datos, int TotalRegistros)> EjecutarConsultaConPaginacionAsync(
        ReporteSiniestrosConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        try
        {
            var filtros = CrearFiltrosConfig(request);
            LogInicioConsultaSiniestrosPaginada(request, pagina, tamanoPagina, filtros);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Diagnóstico: contar total en tabla sin filtros para detectar si el problema es conexión/permisos o filtros
            var totalSinFiltros = await context.DetalleSiniestros.AsNoTracking().CountAsync(cancellationToken);
            _loggerConsola.LogInformation("[Siniestros] Diagnóstico: TotalFilasEnTablaSinFiltros={TotalSinFiltros} (si es 0, la API no ve datos en Fabric; si es >0, el problema son los filtros)", totalSinFiltros);

            var query = AplicarFiltrosSiniestros(context, filtros);

            var queryOrdenada = query
                .OrderByDescending(ds => ds.FechaSiniestro ?? ds.FechaNotificacionSiniestro ?? DateTime.MinValue)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina);

            LogSqlSiniestros(queryOrdenada);

            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
            var resultados = await queryOrdenada.ToListAsync(cancellationToken);
            var datos = _mapper.Map<List<ReporteSiniestrosItemDto>>(resultados);

            LogResultadoConsultaSiniestrosPaginada(totalRegistros, datos.Count, pagina, tamanoPagina);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            LogErrorYRelanzar(MensajeErrorConsultarSiniestros, ex);
            throw;
        }
    }

    /// <summary>
    /// Ejecuta la consulta sin paginación (para exportación)
    /// </summary>
    private async Task<List<ReporteSiniestrosItemDto>> EjecutarConsultaSinPaginacionAsync(
        ReporteSiniestrosExportarRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var filtros = CrearFiltrosConfig(request);
            LogInicioConsultaSiniestrosExportar(request, filtros);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosSiniestros(context, filtros);
            var queryOrdenada = query
                .OrderByDescending(ds => ds.FechaSiniestro ?? ds.FechaNotificacionSiniestro ?? DateTime.MinValue);

            LogSqlSiniestros(queryOrdenada);

            var resultados = await queryOrdenada.ToListAsync(cancellationToken);
            var datos = _mapper.Map<List<ReporteSiniestrosItemDto>>(resultados);

            LogResultadoConsultaSiniestrosExportar(datos.Count);

            return datos;
        }
        catch (Exception ex)
        {
            LogErrorYRelanzar(MensajeErrorConsultarSiniestrosExportar, ex);
            throw;
        }
    }

    /// <summary>
    /// Crea la configuración de filtros desde un request de consulta
    /// </summary>
    private static FiltrosSiniestrosConfig CrearFiltrosConfig(ReporteSiniestrosConsultaRequest request)
    {
        return new FiltrosSiniestrosConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            Sponsors = request.Sponsors,
            GruposProducto = request.GruposProducto,
            Productos = request.Productos,
            Planes = request.Planes,
            IdentificacionTitular = request.IdentificacionTitular,
            NombreTitular = request.NombreTitular,
            EstadoSiniestro = request.EstadoSiniestro,
            FiltrosDinamicos = request.FiltrosDinamicos
        };
    }

    /// <summary>
    /// Crea la configuración de filtros desde un request de exportación
    /// </summary>
    private static FiltrosSiniestrosConfig CrearFiltrosConfig(ReporteSiniestrosExportarRequest request)
    {
        return new FiltrosSiniestrosConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            Sponsors = request.Sponsors,
            GruposProducto = request.GruposProducto,
            Productos = request.Productos,
            Planes = request.Planes,
            IdentificacionTitular = request.IdentificacionTitular,
            NombreTitular = request.NombreTitular,
            EstadoSiniestro = request.EstadoSiniestro,
            FiltrosDinamicos = request.FiltrosDinamicos
        };
    }

    /// <summary>
    /// Registra el error y relanza la excepción
    /// </summary>
    private void LogErrorYRelanzar(string mensaje, Exception ex)
    {
        _loggerEventGrid.Error(
            mensaje,
            ex,
            new Dictionary<string, string>
            {
                { ClaveMensaje, ex.Message }
            });
    }

    /// <summary>
    /// Registra el inicio de la consulta paginada de siniestros con los filtros recibidos.
    /// </summary>
    private void LogInicioConsultaSiniestrosPaginada(
        ReporteSiniestrosConsultaRequest request,
        int pagina,
        int tamanoPagina,
        FiltrosSiniestrosConfig filtros)
    {
        var props = new Dictionary<string, string>
        {
            { "Reporte", "Siniestros" },
            { "FechaDesde", request?.FechaDesde ?? "(null)" },
            { "FechaHasta", request?.FechaHasta ?? "(null)" },
            { "Pagina", pagina.ToString() },
            { "TamanoPagina", tamanoPagina.ToString() },
            { "SponsorsCount", filtros?.Sponsors?.Count.ToString() ?? "0" },
            { "GruposProductoCount", filtros?.GruposProducto?.Count.ToString() ?? "0" },
            { "ProductosCount", filtros?.Productos?.Count.ToString() ?? "0" },
            { "PlanesCount", filtros?.Planes?.Count.ToString() ?? "0" },
            { "IdentificacionTitular", string.IsNullOrEmpty(filtros?.IdentificacionTitular) ? "(null)" : "***" },
            { "NombreTitular", string.IsNullOrEmpty(filtros?.NombreTitular) ? "(null)" : "***" },
            { "EstadoSiniestroCount", filtros?.EstadoSiniestro?.Count.ToString() ?? "0" }
        };
        _loggerEventGrid.Info("Consulta siniestros (paginada): inicio", props);
        _loggerConsola.LogInformation(
            "[Siniestros] Consulta paginada inicio | FechaDesde={FechaDesde} FechaHasta={FechaHasta} Pagina={Pagina} TamanoPagina={TamanoPagina} Sponsors={SponsorsCount} GruposProducto={GruposProductoCount} Productos={ProductosCount} Planes={PlanesCount} EstadoSiniestro={EstadoSiniestroCount}",
            request?.FechaDesde ?? "(null)", request?.FechaHasta ?? "(null)", pagina, tamanoPagina,
            filtros?.Sponsors?.Count ?? 0, filtros?.GruposProducto?.Count ?? 0, filtros?.Productos?.Count ?? 0, filtros?.Planes?.Count ?? 0, filtros?.EstadoSiniestro?.Count ?? 0);
    }

    /// <summary>
    /// Registra el resultado de la consulta paginada de siniestros.
    /// </summary>
    private void LogResultadoConsultaSiniestrosPaginada(int totalRegistros, int registrosEnPagina, int pagina, int tamanoPagina)
    {
        _loggerEventGrid.Info(
            "Consulta siniestros (paginada): resultado",
            new Dictionary<string, string>
            {
                { "Reporte", "Siniestros" },
                { "TotalRegistros", totalRegistros.ToString() },
                { "RegistrosEnPagina", registrosEnPagina.ToString() },
                { "Pagina", pagina.ToString() },
                { "TamanoPagina", tamanoPagina.ToString() }
            });
        _loggerConsola.LogInformation(
            "[Siniestros] Consulta paginada resultado | TotalRegistros={TotalRegistros} RegistrosEnPagina={RegistrosEnPagina} Pagina={Pagina} TamanoPagina={TamanoPagina}",
            totalRegistros, registrosEnPagina, pagina, tamanoPagina);
    }

    /// <summary>
    /// Registra el inicio de la consulta de siniestros para exportar.
    /// </summary>
    private void LogInicioConsultaSiniestrosExportar(ReporteSiniestrosExportarRequest request, FiltrosSiniestrosConfig filtros)
    {
        _loggerEventGrid.Info(
            "Consulta siniestros (exportar): inicio",
            new Dictionary<string, string>
            {
                { "Reporte", "Siniestros" },
                { "FechaDesde", request?.FechaDesde ?? "(null)" },
                { "FechaHasta", request?.FechaHasta ?? "(null)" },
                { "SponsorsCount", filtros?.Sponsors?.Count.ToString() ?? "0" },
                { "GruposProductoCount", filtros?.GruposProducto?.Count.ToString() ?? "0" },
                { "ProductosCount", filtros?.Productos?.Count.ToString() ?? "0" },
                { "PlanesCount", filtros?.Planes?.Count.ToString() ?? "0" },
                { "EstadoSiniestroCount", filtros?.EstadoSiniestro?.Count.ToString() ?? "0" }
            });
        _loggerConsola.LogInformation(
            "[Siniestros] Exportar inicio | FechaDesde={FechaDesde} FechaHasta={FechaHasta} Sponsors={SponsorsCount} GruposProducto={GruposProductoCount} Productos={ProductosCount} Planes={PlanesCount}",
            request?.FechaDesde ?? "(null)", request?.FechaHasta ?? "(null)",
            filtros?.Sponsors?.Count ?? 0, filtros?.GruposProducto?.Count ?? 0, filtros?.Productos?.Count ?? 0, filtros?.Planes?.Count ?? 0);
    }

    /// <summary>
    /// Registra el resultado de la consulta de siniestros para exportar.
    /// </summary>
    private void LogResultadoConsultaSiniestrosExportar(int registrosObtenidos)
    {
        _loggerEventGrid.Info(
            "Consulta siniestros (exportar): resultado",
            new Dictionary<string, string>
            {
                { "Reporte", "Siniestros" },
                { "RegistrosObtenidos", registrosObtenidos.ToString() }
            });
        _loggerConsola.LogInformation("[Siniestros] Exportar resultado | RegistrosObtenidos={RegistrosObtenidos}", registrosObtenidos);
    }

    /// <summary>
    /// Registra el SQL generado por EF Core para la consulta de siniestros (para depuración).
    /// </summary>
    private void LogSqlSiniestros<T>(IQueryable<T> query) where T : class
    {
        try
        {
            var sql = query.ToQueryString();
            _loggerEventGrid.Info(
                "Consulta siniestros: SQL generado",
                new Dictionary<string, string>
                {
                    { "Reporte", "Siniestros" },
                    { "Sql", sql }
                });
            _loggerConsola.LogInformation("[Siniestros] SQL: {Sql}", sql);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Info(
                "Consulta siniestros: no se pudo obtener SQL (ToQueryString no disponible)",
                new Dictionary<string, string>
                {
                    { "Reporte", "Siniestros" },
                    { ClaveMensaje, ex.Message }
                });
            _loggerConsola.LogWarning(ex, "[Siniestros] No se pudo obtener SQL: {Mensaje}", ex.Message);
        }
    }

    /// <summary>
    /// Configuración de filtros para el reporte de siniestros
    /// </summary>
    private sealed class FiltrosSiniestrosConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string? FechaHastaStr { get; set; }
        public List<string>? Sponsors { get; set; }
        public List<string>? GruposProducto { get; set; }
        public List<string>? Productos { get; set; }
        public List<string>? Planes { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public List<string>? EstadoSiniestro { get; set; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de siniestros.
    /// Esto evita la duplicación de código entre la consulta paginada y la de exportación.
    /// 
    /// REGLA: Si algún campo de filtro llega en null, ese filtro NO se aplica.
    /// </summary>
    private static IQueryable<DetalleSiniestro> AplicarFiltrosSiniestros(
        ReportesDbContext context,
        FiltrosSiniestrosConfig filtros)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(filtros.FechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(filtros.FechaDesdeStr)
                ?? throw new ArgumentException(MensajeErrorFechaDesdeInvalida);
        }

        DateTime? fechaHasta = null;
        if (!string.IsNullOrWhiteSpace(filtros.FechaHastaStr))
        {
            fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr)
                ?? throw new ArgumentException(MensajeErrorFechaHastaInvalida);
        }

        var query = context.DetalleSiniestros.AsNoTracking().AsQueryable();
        query = AplicarFiltroFechaSiniestros(query, fechaDesde, fechaHasta);
        query = AplicarFiltroSponsorsSiniestros(query, filtros.Sponsors);
        query = AplicarFiltroGruposProductoSiniestros(query, filtros.GruposProducto);
        query = AplicarFiltroProductosSiniestros(query, filtros.Productos);
        query = AplicarFiltroPlanesSiniestros(query, filtros.Planes);
        query = AplicarFiltroIdentificacionTitularSiniestros(query, filtros.IdentificacionTitular);
        query = AplicarFiltroNombreTitularSiniestros(query, filtros.NombreTitular);
        query = AplicarFiltroEstadoSiniestros(query, filtros.EstadoSiniestro);
        query = AplicarFiltrosDinamicosSiniestros(query, filtros.FiltrosDinamicos);

        return query;
    }

    /// <summary>
    /// Aplica filtros dinámicos (zonificación u otros) sobre ID_JSON, igual que en Cancelaciones, Alertas y Movimiento de Agencias.
    /// </summary>
    private static IQueryable<DetalleSiniestro> AplicarFiltrosDinamicosSiniestros(
        IQueryable<DetalleSiniestro> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, ds => ds.IdJson, null);
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroFechaSiniestros(
        IQueryable<DetalleSiniestro> query,
        DateTime? fechaDesde,
        DateTime? fechaHasta)
    {
        if (!fechaHasta.HasValue)
        {
            if (fechaDesde.HasValue)
            {
                return query.Where(ds =>
                    ds.FechaSiniestro.HasValue &&
                    ds.FechaSiniestro >= fechaDesde.Value);
            }
            return query;
        }

        var fechaHastaExclusiva = fechaHasta.Value.AddDays(DiasAgregarParaFechaExclusiva);

        // Filtrar solo por FECHA_SINIESTRO (no por FechaNotificacionSiniestro)
        if (fechaDesde.HasValue)
        {
            return query.Where(ds =>
                ds.FechaSiniestro.HasValue &&
                ds.FechaSiniestro >= fechaDesde.Value &&
                ds.FechaSiniestro < fechaHastaExclusiva);
        }
        else
        {
            return query.Where(ds =>
                ds.FechaSiniestro.HasValue &&
                ds.FechaSiniestro < fechaHastaExclusiva);
        }
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroSponsorsSiniestros(
        IQueryable<DetalleSiniestro> query,
        List<string>? sponsors)
    {
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(ds => ds.IdSponsor != null && idsValidos.Contains(ds.IdSponsor.Value));
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroGruposProductoSiniestros(
        IQueryable<DetalleSiniestro> query,
        List<string>? gruposProducto)
    {
        var idsValidos = ParsearIdsShort(gruposProducto);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(ds => ds.IdGrupoProducto != null && idsValidos.Contains(ds.IdGrupoProducto.Value));
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroProductosSiniestros(
        IQueryable<DetalleSiniestro> query,
        List<string>? productos)
    {
        // Los productos vienen como strings, no como IDs en este caso
        // Se filtra por el nombre del producto
        if (productos == null || productos.Count == 0)
            return query;

        var productosValidos = productos.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        if (productosValidos.Count == 0)
            return query;

        return query.Where(ds => ds.Producto != null && productosValidos.Contains(ds.Producto));
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroPlanesSiniestros(
        IQueryable<DetalleSiniestro> query,
        List<string>? planes)
    {
        if (planes == null || planes.Count == 0)
            return query;

        var planesValidos = planes.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        if (planesValidos.Count == 0)
            return query;

        return query.Where(ds => ds.Plan != null && planesValidos.Contains(ds.Plan));
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroIdentificacionTitularSiniestros(
        IQueryable<DetalleSiniestro> query,
        string? identificacionTitular)
    {
        if (string.IsNullOrWhiteSpace(identificacionTitular))
            return query;

        // Validación: debe ser numérico y 10 caracteres (se valida en el caso de uso)
        return query.Where(ds => ds.IdentificacionTitular != null && ds.IdentificacionTitular == identificacionTitular);
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroNombreTitularSiniestros(
        IQueryable<DetalleSiniestro> query,
        string? nombreTitular)
    {
        if (string.IsNullOrWhiteSpace(nombreTitular))
            return query;

        // Búsqueda LIKE (case-insensitive)
        var patronBusqueda = $"{PatronLikeComodin}{nombreTitular}{PatronLikeComodin}";
        return query.Where(ds => ds.NombreTitular != null && EF.Functions.Like(ds.NombreTitular, patronBusqueda));
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroEstadoSiniestros(
        IQueryable<DetalleSiniestro> query,
        List<string>? estadosSiniestro)
    {
        // Si no hay filtro de estado, no aplicar nada
        if (estadosSiniestro == null || estadosSiniestro.Count == 0)
            return query;

        var valoresTrim = estadosSiniestro.Where(e => !string.IsNullOrWhiteSpace(e)).Select(e => e.Trim()).ToList();
        if (valoresTrim.Count == 0)
            return query;

        // Si todos los valores son numéricos, filtrar por ID_ESTADO_SINIESTRO.
        // En la BD la columna es varchar y puede ser "3,2" (varios IDs); se busca coincidencia con delimitador de coma.
        var idsEstado = ParsearIdsInt(valoresTrim);
        if (idsEstado.Count == valoresTrim.Count)
        {
            var idsComoString = idsEstado.Select(i => i.ToString()).ToList();
            return query.Where(ds => ds.IdEstadoSiniestro != null && idsComoString.Any(id =>
                ("," + ds.IdEstadoSiniestro + ",").Contains("," + id + ",")));
        }

        // Si no son numéricos, filtrar por ESTADO_SINIESTRO (texto/descripción)
        return query.Where(ds => ds.EstadoSiniestro != null && valoresTrim.Any(estado => ds.EstadoSiniestro.Contains(estado)));
    }

    private static List<int> ParsearIdsInt(List<string> valores)
    {
        var lista = new List<int>();
        foreach (var v in valores)
        {
            if (int.TryParse(v, out var id))
                lista.Add(id);
        }
        return lista;
    }

    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }
}
