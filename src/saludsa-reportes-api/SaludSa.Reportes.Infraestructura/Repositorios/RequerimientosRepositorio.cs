using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq;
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
/// Implementación del repositorio de requerimientos usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class RequerimientosRepositorio : IRequerimientosRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly IMapper _mapper;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y mapper.
    /// </summary>
    public RequerimientosRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <summary>
    /// Consulta requerimientos con los filtros especificados y paginación.
    /// </summary>
    public async Task<(List<ReporteRequerimientosItemDto> Datos, int TotalRegistros)> ConsultarRequerimientosAsync(
        ReporteRequerimientosConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var filtros = new FiltrosRequerimientosConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            Estados = request.Estados,
            TiposSolicitud = request.TiposSolicitud,
            Sponsors = request.Sponsors,
            Usuario = request.Usuario,
            TipoUsuario = request.TipoUsuario,
            FiltrosDinamicos = request.FiltrosDinamicos
        };
        var query = AplicarFiltrosRequerimientos(context, filtros);

        // Materializar y deduplicar antes de paginar para obtener el conteo correcto
        // La tabla no tiene clave primaria, por lo que pueden existir duplicados
        var todosLosResultados = await query
            .OrderByDescending(r => r.FechaNotificacionRequerimiento)
            .ToListAsync(cancellationToken);

        // Deduplicar registros basándose en campos que identifican únicamente un requerimiento
        var resultadosDeduplicados = todosLosResultados
            .DistinctBy(r => new
            {
                r.Solicitud,
                r.IdTipoEvento,
                r.FechaNotificacionRequerimiento,
                r.IdSolicitante,
                r.IdEstado,
                r.Observacion
            })
            .ToList();

        var totalRegistros = resultadosDeduplicados.Count;

        // Aplicar paginación después de deduplicar
        var resultadosPaginados = resultadosDeduplicados
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToList();

        var datos = _mapper.Map<List<ReporteRequerimientosItemDto>>(resultadosPaginados);

        return (datos, totalRegistros);
    }

    /// <summary>
    /// Consulta todas las requerimientos que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    public async Task<List<ReporteRequerimientosItemDto>> ConsultarRequerimientosParaExportarAsync(
        ReporteRequerimientosExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var filtros = new FiltrosRequerimientosConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            Estados = request.Estados,
            TiposSolicitud = request.TiposSolicitud,
            Sponsors = request.Sponsors,
            Usuario = request.Usuario,
            TipoUsuario = request.TipoUsuario,
            FiltrosDinamicos = request.FiltrosDinamicos
        };
        var query = AplicarFiltrosRequerimientos(context, filtros);

        var resultados = await query
            .OrderByDescending(r => r.FechaNotificacionRequerimiento)
            .ToListAsync(cancellationToken);

        // Deduplicar registros basándose en campos que identifican únicamente un requerimiento
        // La tabla no tiene clave primaria, por lo que pueden existir duplicados
        var resultadosDeduplicados = resultados
            .DistinctBy(r => new
            {
                r.Solicitud,
                r.IdTipoEvento,
                r.FechaNotificacionRequerimiento,
                r.IdSolicitante,
                r.IdEstado,
                r.Observacion
            })
            .ToList();

        var datos = _mapper.Map<List<ReporteRequerimientosItemDto>>(resultadosDeduplicados);

        return datos;
    }

    /// <summary>
    /// Configuración de filtros para el reporte de requerimientos
    /// </summary>
    private sealed class FiltrosRequerimientosConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string FechaHastaStr { get; set; } = string.Empty;
        public List<string>? Estados { get; set; }
        public List<string>? TiposSolicitud { get; set; }
        public List<string>? Sponsors { get; set; }
        public string? Usuario { get; set; }
        public string? TipoUsuario { get; set; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de requerimientos.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltrosRequerimientos(
        ReportesDbContext context,
        FiltrosRequerimientosConfig filtros)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(filtros.FechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(filtros.FechaDesdeStr) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        }

        var fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var query = context.DetalleRequerimientos.AsNoTracking().AsQueryable();
        query = AplicarFiltroFechaRequerimientos(query, fechaDesde, fechaHasta);
        query = AplicarFiltroEstadosRequerimientos(query, filtros.Estados);
        query = AplicarFiltroTiposSolicitudRequerimientos(query, filtros.TiposSolicitud);
        query = AplicarFiltroSponsorsRequerimientos(query, filtros.Sponsors);
        query = AplicarFiltroUsuarioRequerimientos(query, filtros.Usuario, filtros.TipoUsuario);
        query = AplicarFiltrosDinamicosRequerimientos(query, filtros.FiltrosDinamicos);

        return query;
    }

    /// <summary>
    /// Aplica filtro por rango de fechas (FechaNotificacionRequerimiento entre fechaDesde y fechaHasta).
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroFechaRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        
        if (fechaDesde.HasValue)
        {
            return query.Where(r => r.FechaNotificacionRequerimiento != null && r.FechaNotificacionRequerimiento >= fechaDesde.Value && r.FechaNotificacionRequerimiento < fechaHastaExclusiva);
        }
        else
        {
            return query.Where(r => r.FechaNotificacionRequerimiento != null && r.FechaNotificacionRequerimiento < fechaHastaExclusiva);
        }
    }

    /// <summary>
    /// Filtra por estados (IDs); si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroEstadosRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        List<string>? estados)
    {
        if (estados == null || estados.Count == 0)
            return query;
        
        var idsValidos = ParsearIdsShort(estados);
        if (idsValidos.Count == 0)
            return query;
            
        return query.Where(r => r.IdEstado != null && idsValidos.Contains(r.IdEstado.Value));
    }

    /// <summary>
    /// Filtra por tipos de solicitud (IDs); si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroTiposSolicitudRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        List<string>? tiposSolicitud)
    {
        if (tiposSolicitud == null || tiposSolicitud.Count == 0)
            return query;
        
        var idsValidos = ParsearIdsShort(tiposSolicitud);
        if (idsValidos.Count == 0)
            return query;
            
        return query.Where(r => r.IdTipoEvento != null && idsValidos.Contains(r.IdTipoEvento.Value));
    }

    /// <summary>
    /// Filtra por sponsors; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroSponsorsRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return query;
        
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
            
        return query.Where(r => r.IdSponsor != null && idsValidos.Contains(r.IdSponsor.Value));
    }

    /// <summary>
    /// Filtra por usuario (nombre o identificación del solicitante).
    /// Si TipoUsuario es "nombre", filtra por NOMBRE_SOLICITANTE.
    /// Si TipoUsuario es "identificacion", filtra por IDENTIFICACION_SOLICITANTE.
    /// Si TipoUsuario es null o vacío, intenta detectar automáticamente:
    /// - Si el valor es numérico → identificación
    /// - Si no → nombre
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroUsuarioRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        string? usuario,
        string? tipoUsuario)
    {
        if (string.IsNullOrWhiteSpace(usuario))
            return query;

        var usuarioNormalizado = usuario.Trim();
        var tipoUsuarioNormalizado = tipoUsuario?.Trim().ToLowerInvariant();

        // Determinar si filtrar por nombre o identificación
        bool filtrarPorNombre;
        bool filtrarPorIdentificacion;

        if (string.IsNullOrWhiteSpace(tipoUsuarioNormalizado))
        {
            // Detección automática: si es numérico → identificación, si no → nombre
            filtrarPorIdentificacion = usuarioNormalizado.All(char.IsDigit);
            filtrarPorNombre = !filtrarPorIdentificacion;
        }
        else
        {
            // Tipo explícito
            filtrarPorNombre = tipoUsuarioNormalizado == "nombre";
            filtrarPorIdentificacion = tipoUsuarioNormalizado == "identificacion" || tipoUsuarioNormalizado == "identificación";
        }

        if (filtrarPorNombre)
        {
            return query.Where(r => r.NombreSolicitante != null && 
                r.NombreSolicitante.Contains(usuarioNormalizado));
        }
        else if (filtrarPorIdentificacion)
        {
            return query.Where(r => r.IdentificacionSolicitante != null && 
                r.IdentificacionSolicitante.Contains(usuarioNormalizado));
        }

        return query;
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
    private static IQueryable<DetalleRequerimiento> AplicarFiltrosDinamicosRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                query = query.Where(r => r.IdJson != null && EF.Functions.Like(r.IdJson, pattern));
            }
        }

        return query;
    }
}
