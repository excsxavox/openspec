using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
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
    private const string GrupoEstadoTodos = "TODOS";
    private const string GrupoEstadoCerrados = "CERRADOS";
    private const string GrupoEstadoPendientes = "PENDIENTES";
    private const string GrupoEstadoPorNotificar = "POR NOTIFICAR";
    private const string GrupoEstadoPorNotificarAlternativo = "POR_NOTIFICAR";
    private const string EstadoCerrado = "Cerrado";
    private const string EstadoNegadoCerrado = "Negado Cerrado";
    private const string EstadoPagadoCerrado = "Pagado Cerrado";
    private const string EstadoPendiente = "Pendiente";
    private const string EstadoPagadoParcialmente = "Pagado Parcialmente";
    private const string EstadoPorNotificar = "Por Notificar";
    private const string MensajeErrorConsultarSiniestros = "Error al consultar siniestros";
    private const string MensajeErrorConsultarSiniestrosExportar = "Error al consultar siniestros para exportar";
    private const string MensajeErrorFechaDesdeInvalida = "El campo 'FechaDesde' no pudo ser convertido a fecha válida.";
    private const string MensajeErrorFechaHastaInvalida = "El campo 'FechaHasta' no pudo ser convertido a fecha válida.";
    private const string PatronLikeComodin = "%";
    private const int DiasAgregarParaFechaExclusiva = 1;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    public SiniestrosRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var filtros = CrearFiltrosConfig(request);
            var query = AplicarFiltrosSiniestros(context, filtros);

            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(ds => ds.FechaSiniestro ?? ds.FechaNotificacionSiniestro ?? DateTime.MinValue)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteSiniestrosItemDto>>(resultados);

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
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var filtros = CrearFiltrosConfig(request);
            var query = AplicarFiltrosSiniestros(context, filtros);

            var resultados = await query
                .OrderByDescending(ds => ds.FechaSiniestro ?? ds.FechaNotificacionSiniestro ?? DateTime.MinValue)
                .ToListAsync(cancellationToken);

            return _mapper.Map<List<ReporteSiniestrosItemDto>>(resultados);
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
            GrupoEstado = request.GrupoEstado,
            Transaccion = request.Transaccion,
            EstadoTransaccion = request.EstadoTransaccion,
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
            GrupoEstado = request.GrupoEstado,
            Transaccion = request.Transaccion,
            EstadoTransaccion = request.EstadoTransaccion,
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
    /// Configuración de filtros para el reporte de siniestros
    /// </summary>
    private sealed class FiltrosSiniestrosConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string FechaHastaStr { get; set; } = string.Empty;
        public List<string>? Sponsors { get; set; }
        public List<string>? GruposProducto { get; set; }
        public List<string>? Productos { get; set; }
        public List<string>? Planes { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public string? GrupoEstado { get; set; }
        public string? Transaccion { get; set; }
        public string? EstadoTransaccion { get; set; }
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

        var fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr) 
            ?? throw new ArgumentException(MensajeErrorFechaHastaInvalida);

        var query = context.DetalleSiniestros.AsNoTracking().AsQueryable();
        query = AplicarFiltroFechaSiniestros(query, fechaDesde, fechaHasta);
        query = AplicarFiltroSponsorsSiniestros(query, filtros.Sponsors);
        query = AplicarFiltroGruposProductoSiniestros(query, filtros.GruposProducto);
        query = AplicarFiltroProductosSiniestros(query, filtros.Productos);
        query = AplicarFiltroPlanesSiniestros(query, filtros.Planes);
        query = AplicarFiltroIdentificacionTitularSiniestros(query, filtros.IdentificacionTitular);
        query = AplicarFiltroNombreTitularSiniestros(query, filtros.NombreTitular);
        query = AplicarFiltroEstadoSiniestros(query, filtros.GrupoEstado, filtros.Transaccion, filtros.EstadoTransaccion);
        query = AplicarFiltrosDinamicosSiniestros(query, filtros.FiltrosDinamicos);

        return query;
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroFechaSiniestros(
        IQueryable<DetalleSiniestro> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var fechaHastaExclusiva = fechaHasta.AddDays(DiasAgregarParaFechaExclusiva);
        
        // Filtrar por FechaSiniestro o FechaNotificacionSiniestro
        if (fechaDesde.HasValue)
        {
            return query.Where(ds => 
                (ds.FechaSiniestro.HasValue && ds.FechaSiniestro >= fechaDesde.Value && ds.FechaSiniestro < fechaHastaExclusiva) ||
                (ds.FechaNotificacionSiniestro.HasValue && ds.FechaNotificacionSiniestro >= fechaDesde.Value && ds.FechaNotificacionSiniestro < fechaHastaExclusiva));
        }
        else
        {
            return query.Where(ds => 
                (ds.FechaSiniestro.HasValue && ds.FechaSiniestro < fechaHastaExclusiva) ||
                (ds.FechaNotificacionSiniestro.HasValue && ds.FechaNotificacionSiniestro < fechaHastaExclusiva));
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
        string? grupoEstado,
        string? transaccion,
        string? estadoTransaccion)
    {
        // Si no hay filtros de estado, no aplicar nada
        if (string.IsNullOrWhiteSpace(grupoEstado) && string.IsNullOrWhiteSpace(transaccion) && string.IsNullOrWhiteSpace(estadoTransaccion))
            return query;

        // El filtro se aplica sobre el campo ESTADO_SINIESTRO
        // La lógica de dependencias se valida en el caso de uso
        // Aquí solo aplicamos el filtro final si se proporciona estadoTransaccion
        if (!string.IsNullOrWhiteSpace(estadoTransaccion))
        {
            return query.Where(ds => ds.EstadoSiniestro != null && ds.EstadoSiniestro.Contains(estadoTransaccion));
        }
        
        // Si solo hay transaccion, filtrar por transacción
        if (!string.IsNullOrWhiteSpace(transaccion))
        {
            return query.Where(ds => ds.EstadoSiniestro != null && ds.EstadoSiniestro.Contains(transaccion));
        }
        
        // Si solo hay grupoEstado, aplicar filtro según el grupo
        if (!string.IsNullOrWhiteSpace(grupoEstado))
        {
            return AplicarFiltroPorGrupoEstado(query, grupoEstado);
        }

        return query;
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroPorGrupoEstado(
        IQueryable<DetalleSiniestro> query,
        string grupoEstado)
    {
        var grupoEstadoUpper = grupoEstado.ToUpperInvariant();
        
        if (grupoEstadoUpper == GrupoEstadoTodos)
        {
            return query; // No filtrar
        }

        if (grupoEstadoUpper == GrupoEstadoCerrados)
        {
            return FiltrarPorEstadosCerrados(query);
        }

        if (grupoEstadoUpper == GrupoEstadoPendientes)
        {
            return FiltrarPorEstadosPendientes(query);
        }

        if (grupoEstadoUpper == GrupoEstadoPorNotificar || grupoEstadoUpper == GrupoEstadoPorNotificarAlternativo)
        {
            return FiltrarPorEstadoPorNotificar(query);
        }

        return query;
    }

    private static IQueryable<DetalleSiniestro> FiltrarPorEstadosCerrados(IQueryable<DetalleSiniestro> query)
    {
        return query.Where(ds => ds.EstadoSiniestro != null && 
            (ds.EstadoSiniestro.Contains(EstadoCerrado) || 
             ds.EstadoSiniestro.Contains(EstadoNegadoCerrado) || 
             ds.EstadoSiniestro.Contains(EstadoPagadoCerrado)));
    }

    private static IQueryable<DetalleSiniestro> FiltrarPorEstadosPendientes(IQueryable<DetalleSiniestro> query)
    {
        return query.Where(ds => ds.EstadoSiniestro != null && 
            (ds.EstadoSiniestro.Contains(EstadoPendiente) || 
             ds.EstadoSiniestro.Contains(EstadoPagadoParcialmente)));
    }

    private static IQueryable<DetalleSiniestro> FiltrarPorEstadoPorNotificar(IQueryable<DetalleSiniestro> query)
    {
        return query.Where(ds => ds.EstadoSiniestro != null && 
            ds.EstadoSiniestro.Contains(EstadoPorNotificar));
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltrosDinamicosSiniestros(
        IQueryable<DetalleSiniestro> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                query = query.Where(ds => ds.IdJson != null && EF.Functions.Like(ds.IdJson, pattern));
            }
        }

        return query;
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
