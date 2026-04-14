using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de requerimientos usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class RequerimientosRepositorio : IRequerimientosRepositorio
{
    /// <summary>Valor del backend que indica no filtrar por estado (solo sponsor y fecha).</summary>
    private const string ESTADO_TODOS = "TODOS";

    /// <summary>
    /// Tamaño de lote para exportación en paralelo.
    /// </summary>
    private const int TamanoPaginaExportacionRequerimientos = 2000;

    /// <summary>
    /// Grado máximo de paralelismo al materializar lotes de exportación.
    /// </summary>
    private const int GradoParalelismoMaximoExportacionRequerimientos = 4;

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
        var queryBase = AplicarFiltrosRequerimientos(context, filtros);

        var totalRegistros = await queryBase.CountAsync(cancellationToken);

        // Aplicar paginación y materializar requerimientos
        var requerimientosPaginados = await queryBase
            .OrderByDescending(r => r.FechaNotificacionRequerimiento)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        var datos = _mapper.Map<List<ReporteRequerimientosItemDto>>(requerimientosPaginados);

        return (datos, totalRegistros);
    }

    /// <summary>
    /// Consulta todas las requerimientos que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    public async Task<List<ReporteRequerimientosItemDto>> ConsultarRequerimientosParaExportarAsync(
        ReporteRequerimientosExportarRequest request,
        CancellationToken cancellationToken = default)
    {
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

        List<DetalleRequerimiento> requerimientos;
        await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
        {
            var queryBase = AplicarFiltrosRequerimientos(contextExport, filtros);
            var totalRegistros = await queryBase.CountOptimizadoAsync(cancellationToken);
            if (totalRegistros == 0)
                return new List<ReporteRequerimientosItemDto>();

            requerimientos = await ExportarRequerimientosPorLotesParaleloAsync(
                filtros,
                totalRegistros,
                cancellationToken);
        }

        return _mapper.Map<List<ReporteRequerimientosItemDto>>(requerimientos);
    }

    /// <summary>
    /// Materializa la exportación en ventanas <c>OFFSET</c>/<c>FETCH</c> paralelas con un contexto por lote.
    /// El orden coincide con la consulta paginada (<c>FechaNotificacionRequerimiento</c> descendente).
    /// </summary>
    /// <param name="filtros">Mismos filtros que el conteo previo.</param>
    /// <param name="totalRegistros">Total ya calculado con la misma query base.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    private async Task<List<DetalleRequerimiento>> ExportarRequerimientosPorLotesParaleloAsync(
        FiltrosRequerimientosConfig filtros,
        int totalRegistros,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (totalRegistros + TamanoPaginaExportacionRequerimientos - 1) / TamanoPaginaExportacionRequerimientos;
        var resultadosPorPagina = new List<DetalleRequerimiento>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionRequerimientos,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionRequerimientos;
                var cantidad = Math.Min(TamanoPaginaExportacionRequerimientos, totalRegistros - inicio);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryPorVentana = AplicarFiltrosRequerimientos(contextPagina, filtros)
                    .OrderByDescending(r => r.FechaNotificacionRequerimiento)
                    .Skip(inicio)
                    .Take(cantidad);

                resultadosPorPagina[indicePagina] = await queryPorVentana.ToListAsync(ct);
            });

        return resultadosPorPagina.SelectMany(static pagina => pagina).ToList();
    }

    /// <summary>
    /// Configuración de filtros para el reporte de requerimientos
    /// </summary>
    private sealed class FiltrosRequerimientosConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string? FechaHastaStr { get; set; }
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

        DateTime? fechaHasta = null;
        if (!string.IsNullOrWhiteSpace(filtros.FechaHastaStr))
        {
            fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        }
        else if (string.IsNullOrWhiteSpace(filtros.Usuario))
        {
            throw new ArgumentException("El campo 'FechaHasta' es obligatorio y no puede estar vacío cuando no se proporciona un titular.");
        }

        var query = context.DetalleRequerimientos.AsNoTracking().AsQueryable();
        
        if (fechaHasta.HasValue)
        {
            query = AplicarFiltroFechaRequerimientos(query, fechaDesde, fechaHasta.Value);
        }
        query = AplicarFiltroEstadosRequerimientos(query, filtros.Estados);
        query = AplicarFiltroTiposSolicitudRequerimientos(query, filtros.TiposSolicitud);
        query = AplicarFiltroSponsorsRequerimientos(query, filtros.Sponsors);
        query = AplicarFiltroUsuarioRequerimientos(query, filtros.Usuario, filtros.TipoUsuario);
        query = AplicarFiltrosDinamicosRequerimientos(query);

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
    /// Filtra por estados (texto del campo ESTADO).
    /// El frontend envía los códigos de estado como texto.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroEstadosRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        List<string>? estados)
    {
        if (estados == null || estados.Count == 0)
            return query;

        if (estados.Any(e => e?.ToUpperInvariant() == ESTADO_TODOS))
            return query;

        // Filtro directo por la lista de strings (campo Estado)
        return query.Where(r => r.Estado != null && estados.Contains(r.Estado));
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
            return query.Where(r => 
                (r.NombreSolicitante != null && r.NombreSolicitante.Contains(usuarioNormalizado)) ||
                (r.NombreTutular != null && r.NombreTutular.Contains(usuarioNormalizado)));
        }
        else if (filtrarPorIdentificacion)
        {
            return query.Where(r => 
                (r.IdentificacionSolicitante != null && r.IdentificacionSolicitante.Contains(usuarioNormalizado)) ||
                (r.IdentificacionTitular != null && r.IdentificacionTitular.Contains(usuarioNormalizado)));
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
    /// La tabla sl_rp_requerimientos no tiene columna ID_JSON; los filtros dinámicos no se aplican.
    /// Cuando la tabla incluya ID_JSON, descomentar la lógica de filtrado.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltrosDinamicosRequerimientos(
        IQueryable<DetalleRequerimiento> query)
    {
        // sl_rp_requerimientos no tiene ID_JSON ni DESCRIPCION_JSON; filtros dinámicos ignorados
        return query;
    }
}
