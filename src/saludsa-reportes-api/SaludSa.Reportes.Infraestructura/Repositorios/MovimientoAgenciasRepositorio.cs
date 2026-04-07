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
/// Implementación del repositorio de movimientos de agencias usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class MovimientoAgenciasRepositorio : IMovimientoAgenciasRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";

    /// <summary>
    /// Tamaño de lote para exportación en paralelo.
    /// </summary>
    private const int TamanoPaginaExportacionMovimientoAgencias = 2000;

    /// <summary>
    /// Grado máximo de paralelismo al materializar lotes de exportación.
    /// </summary>
    private const int GradoParalelismoMaximoExportacionMovimientoAgencias = 4;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto, logger y mapper.
    /// </summary>
    public MovimientoAgenciasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <summary>
    /// Consulta movimientos de agencias con los filtros especificados y paginación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, sponsors, perfiles, usuario, zonificación)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros que coinciden con los filtros</returns>
    public async Task<(List<ReporteMovimientoAgenciasItemDto> Datos, int TotalRegistros)> ConsultarMovimientoAgenciasAsync(
        ReporteMovimientoAgenciasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var (fechaDesde, fechaHasta) = ObtenerFechas(request.FechaDesde, request.FechaHasta);

            var configFiltros = new FiltrosMovimientoAgenciasConfig
            {
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                Sponsors = request.Sponsors,
                Perfiles = request.Perfiles,
                NombreUsuario = request.NombreUsuario,
                FiltrosDinamicos = request.FiltrosDinamicos,
                SeleccionadoTodos = request.SeleccionadoTodos
            };

            var query = AplicarFiltrosMovimientoAgencias(context, configFiltros);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(ma => ma.FechaEntrada)
                .ThenBy(ma => ma.NombreVendedor)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteMovimientoAgenciasItemDto>>(resultados, opt =>
            {
                opt.Items["FechaDesde"] = fechaDesde;
                opt.Items["FechaHasta"] = fechaHasta;
            });

            return (datos, totalRegistros);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al consultar movimientos de agencias";
            _loggerEventGrid.Error(
                mensaje,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException(mensaje, ex);
        }
    }

    public async Task<List<ReporteMovimientoAgenciasItemDto>> ConsultarMovimientoAgenciasParaExportarAsync(
        ReporteMovimientoAgenciasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (fechaDesde, fechaHasta) = ObtenerFechas(request.FechaDesde, request.FechaHasta);

            var configFiltros = new FiltrosMovimientoAgenciasConfig
            {
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                Sponsors = request.Sponsors,
                Perfiles = request.Perfiles,
                NombreUsuario = request.NombreUsuario,
                FiltrosDinamicos = request.FiltrosDinamicos,
                SeleccionadoTodos = request.SeleccionadoTodos
            };

            List<MovimientoAgencia> resultados;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var query = AplicarFiltrosMovimientoAgencias(contextExport, configFiltros);
                var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
                if (totalRegistros == 0)
                    return new List<ReporteMovimientoAgenciasItemDto>();

                resultados = await ExportarMovimientoAgenciasPorLotesParaleloAsync(
                    configFiltros,
                    totalRegistros,
                    cancellationToken);
            }

            return _mapper.Map<List<ReporteMovimientoAgenciasItemDto>>(resultados, opt =>
            {
                opt.Items["FechaDesde"] = fechaDesde;
                opt.Items["FechaHasta"] = fechaHasta;
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al consultar movimientos de agencias para exportar";
            _loggerEventGrid.Error(
                mensaje,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException(mensaje, ex);
        }
    }

    /// <summary>
    /// Materializa la exportación en ventanas <c>OFFSET</c>/<c>FETCH</c> disjuntas con paralelismo acotado y un contexto por lote.
    /// La proyección con <c>DimAgencias</c> no garantiza una clave surrogate única en el modelo; el orden replica la consulta paginada.
    /// </summary>
    /// <param name="configFiltros">Mismos filtros que el conteo previo.</param>
    /// <param name="totalRegistros">Total ya calculado.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Entidades en orden por fecha de entrada descendente y nombre de vendedor.</returns>
    private async Task<List<MovimientoAgencia>> ExportarMovimientoAgenciasPorLotesParaleloAsync(
        FiltrosMovimientoAgenciasConfig configFiltros,
        int totalRegistros,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (totalRegistros + TamanoPaginaExportacionMovimientoAgencias - 1) / TamanoPaginaExportacionMovimientoAgencias;
        var resultadosPorPagina = new List<MovimientoAgencia>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionMovimientoAgencias,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionMovimientoAgencias;
                var cantidad = Math.Min(TamanoPaginaExportacionMovimientoAgencias, totalRegistros - inicio);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryPorVentana = AplicarFiltrosMovimientoAgencias(contextPagina, configFiltros)
                    .OrderByDescending(ma => ma.FechaEntrada)
                    .ThenBy(ma => ma.NombreVendedor)
                    .Skip(inicio)
                    .Take(cantidad);

                resultadosPorPagina[indicePagina] = await queryPorVentana.ToListAsync(ct);
            });

        return resultadosPorPagina.SelectMany(static pagina => pagina).ToList();
    }

    private static (DateTime? FechaDesde, DateTime FechaHasta) ObtenerFechas(string? fechaDesdeStr, string fechaHastaStr)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(fechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(fechaDesdeStr)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            fechaDesde = fechaDesde.Value.Date;
        }

        var fechaHasta = Formato.StringToDateTime(fechaHastaStr)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        // Se ajusta la fecha hasta el último tik del día para asegurar que la comparación sea inclusiva.
        fechaHasta = fechaHasta.Date.AddDays(1).AddTicks(-1);

        return (fechaDesde, fechaHasta);
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltrosMovimientoAgencias(
        ReportesDbContext context,
        FiltrosMovimientoAgenciasConfig filtros)
    {
        var baseQuery = context.MovimientosAgencias.AsNoTracking().AsQueryable();

        // Realizamos el JOIN con DimAgencias para asegurar el nombre correcto de la agencia
        // Esto responde al requerimiento de mostrar NOMBRE_AGENCIA de la tabla maestra
        var query = from ma in baseQuery
                    join ag in context.DimAgencias.AsNoTracking() on ma.IdAgencia equals ag.IdAgencia into agGroup
                    from ag in agGroup.DefaultIfEmpty()
                    select new MovimientoAgencia
                    {
                        IdSponsor = ma.IdSponsor,
                        Sponsor = ma.Sponsor,
                        IdAgencia = ma.IdAgencia,
                        // Se usa ag.IdAgencia != null en lugar de ag != null porque DimAgencia es una entidad sin clave (keyless)
                        // y EF Core no puede traducir comparaciones directas de la entidad a SQL.
                        NombreAgencia = ag.IdAgencia != null ? ag.NombreAgencia : ma.NombreAgencia,
                        IdVendedor = ma.IdVendedor,
                        IdentificacionVendedor = ma.IdentificacionVendedor,
                        NombreVendedor = ma.NombreVendedor,
                        IdPerfil = ma.IdPerfil,
                        Perfil = ma.Perfil,
                        IdUsuarioHistorico = ma.IdUsuarioHistorico,
                        IdJson = ma.IdJson,
                        DescripcionJson = ma.DescripcionJson,
                        FechaEntrada = ma.FechaEntrada,
                        FechaSalida = ma.FechaSalida,
                        FechaCarga = ma.FechaCarga
                    };

        query = AplicarFiltroFechaMovimientoAgencias(query, filtros.FechaDesde, filtros.FechaHasta);

        var seleccionadoTodos = filtros.SeleccionadoTodos ?? new List<string>();

        // Solo aplicamos filtros si NO están marcados como "Todos"
        if (!seleccionadoTodos.Any(s => s.Equals("sponsor", StringComparison.OrdinalIgnoreCase)))
            query = AplicarFiltroSponsorsMovimientoAgencias(query, filtros.Sponsors);

        if (!seleccionadoTodos.Any(s => s.Equals("perfiles", StringComparison.OrdinalIgnoreCase)))
            query = AplicarFiltroPerfilesMovimientoAgencias(query, filtros.Perfiles);

        if (!seleccionadoTodos.Any(s => s.Equals("usuarios", StringComparison.OrdinalIgnoreCase)))
            query = AplicarFiltroNombreUsuarioMovimientoAgencias(query, filtros.NombreUsuario);

        // Los filtros dinámicos también deben respetar SeleccionadoTodos
        var filtrosDinamicosFiltrados = filtros.FiltrosDinamicos?
            .Where(f => !seleccionadoTodos.Any(s => s.Equals(f.Key, StringComparison.OrdinalIgnoreCase)))
            .ToDictionary(f => f.Key, f => f.Value);

        query = AplicarFiltrosDinamicosMovimientoAgencias(query, filtrosDinamicosFiltrados);

        return query;
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltroFechaMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        // SQL: m.FECHA_ENTRADA <= f.prm_fecha_fin AND (m.FECHA_SALIDA >= f.prm_fecha_ini OR m.FECHA_SALIDA='1900-01-01')
        // En C#, fechaHasta ya tiene el final del día (23:59:59)
        var fechaNull = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return query.Where(ma => ma.FechaEntrada != null &&
            ma.FechaEntrada <= fechaHasta &&
            (!fechaDesde.HasValue || !ma.FechaSalida.HasValue || ma.FechaSalida >= fechaDesde.Value || ma.FechaSalida == fechaNull));
    }

    private sealed class FiltrosMovimientoAgenciasConfig
    {
        public DateTime? FechaDesde { get; set; }
        public DateTime FechaHasta { get; set; }
        public List<string>? Sponsors { get; set; }
        public List<string>? Perfiles { get; set; }
        public List<string>? NombreUsuario { get; set; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
        public List<string>? SeleccionadoTodos { get; set; }
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltroSponsorsMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        List<string>? sponsors)
    {
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(ma => ma.IdSponsor != null && idsValidos.Contains(ma.IdSponsor.Value));
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltroPerfilesMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        List<string>? perfiles)
    {
        if (perfiles == null || perfiles.Count == 0)
            return query;

        // El usuario solicita filtrar por ID de perfil (ID_PERFIL)
        // Intentamos parsear los valores a short. Si son IDs, filtramos por IdPerfil.
        var idsValidos = perfiles
            .Where(p => !string.IsNullOrWhiteSpace(p) && short.TryParse(p.Trim(), out _))
            .Select(p => short.Parse(p.Trim()))
            .ToList();

        if (idsValidos.Count > 0)
        {
            return query.Where(ma => ma.IdPerfil != null && idsValidos.Contains(ma.IdPerfil.Value));
        }

        // Si no son IDs (p.ej. nombres), filtramos por el nombre del perfil como fallback
        var perfilesLimpios = perfiles.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).ToList();
        return query.Where(ma => ma.Perfil != null && perfilesLimpios.Contains(ma.Perfil));
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltroNombreUsuarioMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        List<string>? idsUsuarios)
    {
        if (idsUsuarios == null || idsUsuarios.Count == 0)
            return query;

        // El frontend envía IDs numéricos de Affinity (ID_VENDEDOR) como strings.
        // Se parsean a short y se filtra con WHERE ID_VENDEDOR IN (...).
        var idsValidos = idsUsuarios
            .Where(id => !string.IsNullOrWhiteSpace(id) && short.TryParse(id.Trim(), out _))
            .Select(id => short.Parse(id.Trim()))
            .ToList();

        if (idsValidos.Count == 0)
            return query;

        return query.Where(ma => ma.IdVendedor != null && idsValidos.Contains(ma.IdVendedor.Value));
    }


    private static IQueryable<MovimientoAgencia> AplicarFiltrosDinamicosMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        // En Fabric se recomienda usar preferirLike: true para evitar problemas con JSON_VALUE y TRY_CAST
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, ma => ma.IdJson, null, preferirLike: true);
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
