using System.Text.Json;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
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
            var filtros = CrearFiltrosConfig(request);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosSiniestros(context, filtros);

            var queryOrdenada = query
                .OrderByDescending(ds => ds.FechaSiniestro ?? ds.FechaNotificacionSiniestro ?? DateTime.MinValue)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina);

            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
            var resultados = await queryOrdenada.ToListAsync(cancellationToken);
            var datos = _mapper.Map<List<ReporteSiniestrosItemDto>>(resultados);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            LogErrorYRelanzar(MensajeErrorConsultarSiniestros, ex);
            throw new ErrorOperacionException(MensajeErrorConsultarSiniestros, ex);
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

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosSiniestros(context, filtros);
            var queryOrdenada = query
                .OrderByDescending(ds => ds.FechaSiniestro ?? ds.FechaNotificacionSiniestro ?? DateTime.MinValue);

            var resultados = await queryOrdenada.ToListAsync(cancellationToken);
            var datos = _mapper.Map<List<ReporteSiniestrosItemDto>>(resultados);

            return datos;
        }
        catch (Exception ex)
        {
            LogErrorYRelanzar(MensajeErrorConsultarSiniestrosExportar, ex);
            throw new ErrorOperacionException(MensajeErrorConsultarSiniestrosExportar, ex);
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
            GrupoEstado = request.GrupoEstado,
            Transaccion = request.Transaccion,
            SeleccionadoTodos = request.SeleccionadoTodos,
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
            GrupoEstado = request.GrupoEstado,
            Transaccion = request.Transaccion,
            SeleccionadoTodos = request.SeleccionadoTodos,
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
        public string? FechaHastaStr { get; set; }
        public List<string>? Sponsors { get; set; }
        public List<string>? GruposProducto { get; set; }
        public List<string>? Productos { get; set; }
        public List<string>? Planes { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public List<string>? EstadoSiniestro { get; set; }
        public List<string>? GrupoEstado { get; set; }
        public List<string>? Transaccion { get; set; }
        public List<string>? SeleccionadoTodos { get; set; }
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
        query = AplicarFiltroProductosSiniestros(query, filtros.Productos, filtros.SeleccionadoTodos);
        query = AplicarFiltroPlanesSiniestros(query, filtros.Planes, filtros.SeleccionadoTodos);
        query = AplicarFiltroIdentificacionTitularSiniestros(query, filtros.IdentificacionTitular);
        query = AplicarFiltroNombreTitularSiniestros(query, filtros.NombreTitular);
        
        // Aplicar filtros de estado y transacción sobre la columna ID_ESTADO_SINIESTRO
        query = AplicarFiltrosDeEstadoYTransaccion(query, filtros);
        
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
        List<string>? productos,
        List<string>? seleccionadoTodos)
    {
        if (productos == null || productos.Count == 0 || (seleccionadoTodos != null && seleccionadoTodos.Contains("productos")))
            return query;

        var productosValidos = productos.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        if (productosValidos.Count == 0)
            return query;

        // El reporte filtra por el nombre (texto).

        return query.Where(ds => ds.Producto != null && productosValidos.Contains(ds.Producto));
    }

    private static IQueryable<DetalleSiniestro> AplicarFiltroPlanesSiniestros(
        IQueryable<DetalleSiniestro> query,
        List<string>? planes,
        List<string>? seleccionadoTodos)
    {
        if (planes == null || planes.Count == 0 || (seleccionadoTodos != null && seleccionadoTodos.Contains("planes")))
            return query;

        var planesValidos = planes.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        if (planesValidos.Count == 0)
            return query;

        // El reporte filtra por el nombre (texto).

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

    /// <summary>
    /// Aplica los filtros de estado (EstadoSiniestro, GrupoEstado) y transacción.
    /// Todos estos filtros suelen apuntar a la misma columna ID_ESTADO_SINIESTRO o similar en la BD.
    /// Se aplican como intersección (AND) si vienen varios tipos, pero internamente cada uno puede ser multiselect (OR).
    /// </summary>
    private static IQueryable<DetalleSiniestro> AplicarFiltrosDeEstadoYTransaccion(
        IQueryable<DetalleSiniestro> query,
        FiltrosSiniestrosConfig filtros)
    {
        // 1. Filtro de Estado Siniestro (legacy o texto descriptivo)
        query = AplicarFiltroEstadoSiniestros(query, filtros.EstadoSiniestro);

        // 2. Filtro de Grupo de Estado (IDs numéricos del catálogo)
        query = AplicarFiltroGenericoPorComas(query, filtros.GrupoEstado, null, "grupoEstado");

        // 3. Filtro de Transacción (IDs numéricos del catálogo)
        query = AplicarFiltroGenericoPorComas(query, filtros.Transaccion, filtros.SeleccionadoTodos, "transaccion");

        return query;
    }

    /// <summary>
    /// Aplica un filtro genérico sobre la columna ID_ESTADO_SINIESTRO que puede contener valores separados por comas.
    /// </summary>
    private static IQueryable<DetalleSiniestro> AplicarFiltroGenericoPorComas(
        IQueryable<DetalleSiniestro> query,
        List<string>? valores,
        List<string>? seleccionadoTodos,
        string etiquetaSeleccionadoTodos)
    {
        if (valores == null || valores.Count == 0 || (seleccionadoTodos != null && seleccionadoTodos.Contains(etiquetaSeleccionadoTodos)))
            return query;

        var valoresTrim = valores
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim())
            .ToList();
        if (valoresTrim.Count == 0)
            return query;

        var idsValidos = ParsearIdsInt(valoresTrim);
        if (idsValidos.Count == 0)
            return query;

        // Construir la condición OR para los IDs proporcionados
        // Se asume que ID_ESTADO_SINIESTRO en la BD puede ser ej. "3,2"
        // La lógica ideal en SQL es: (',' + ID_ESTADO_SINIESTRO + ',') LIKE '%,ID,%'
        // En EF Core con Fabric, usamos Includes si es posible o Like.
        
        var predicado = PredicateBuilder.False<DetalleSiniestro>();
        foreach (var id in idsValidos)
        {
            var idStr = id.ToString();
            var patronBusqueda = $",{idStr},";
            predicado = predicado.Or(ds => ds.IdEstadoSiniestro != null && ("," + ds.IdEstadoSiniestro + ",").Contains(patronBusqueda));
        }

        return query.Where(predicado);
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
        var idsEstado = ParsearIdsInt(valoresTrim);
        if (idsEstado.Count == valoresTrim.Count)
        {
            var predicado = PredicateBuilder.False<DetalleSiniestro>();
            foreach (var id in idsEstado)
            {
                var idStr = id.ToString();
                var patronBusqueda = $",{idStr},";
                predicado = predicado.Or(ds => ds.IdEstadoSiniestro != null && ("," + ds.IdEstadoSiniestro + ",").Contains(patronBusqueda));
            }
            return query.Where(predicado);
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
