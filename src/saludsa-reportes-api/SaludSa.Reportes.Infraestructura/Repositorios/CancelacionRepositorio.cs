using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de cancelaciones usando LINQ sobre
/// sl_rp_cancelaciones_automaticas y sl_rp_cancelaciones_retenidas.
/// </summary>
public class CancelacionRepositorio : ICancelacionRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";

    /// <summary>
    /// Tamaño de lote para exportación en paralelo.
    /// </summary>
    private const int TamanoPaginaExportacionCancelaciones = 2000;

    /// <summary>
    /// Grado máximo de paralelismo al materializar lotes de exportación.
    /// </summary>
    private const int GradoParalelismoMaximoExportacionCancelaciones = 4;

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
    public async Task<(List<ReporteCancelacionesItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesAsync(
        ReporteCancelacionesFiltrosRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var filtros = ConstruirFiltrosConsulta(request);

            var query = CancelacionesQueryBuilder.ConstruirQuery(context, filtros);

            var totalRegistros = await query.CountAsync(cancellationToken);

            var offset = (pagina - 1) * tamanoPagina;
            var filas = await query
                .Skip(offset)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteCancelacionesItemDto>>(filas);
            await CompletarPlanCuandoVacioAsync(datos, cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al consultar cancelaciones";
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
    /// Consulta todas las cancelaciones que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    public async Task<List<ReporteCancelacionesItemDto>> ConsultarCancelacionesParaExportarAsync(
        ReporteCancelacionesFiltrosRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var filtros = ConstruirFiltrosConsulta(request);

            List<CancelacionVistaRow> filas;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var query = CancelacionesQueryBuilder.ConstruirQuery(contextExport, filtros);
                var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
                if (totalRegistros == 0)
                    return new List<ReporteCancelacionesItemDto>();

                filas = await ExportarCancelacionesPorLotesOffsetEnParaleloAsync(
                    filtros,
                    totalRegistros,
                    cancellationToken);
            }

            var datos = _mapper.Map<List<ReporteCancelacionesItemDto>>(filas);
            await CompletarPlanCuandoVacioAsync(datos, cancellationToken);

            return datos;
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al consultar cancelaciones para exportar";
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
    /// Materializa la exportación por ventanas <c>OFFSET</c>/<c>FETCH</c> disjuntas con paralelismo acotado y un contexto por lote.
    /// Se usa offset en lugar de lotes por <c>IdClientePlanProducto</c> porque en modo consolidado la unión puede devolver más de una fila por contrato.
    /// </summary>
    /// <param name="filtros">Mismos filtros que la consulta de exportación.</param>
    /// <param name="totalRegistros">Total ya calculado con los mismos filtros.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Filas en el mismo orden que <see cref="CancelacionesQueryBuilder.ConstruirQuery"/> (<c>FechaRegistro</c> descendente).</returns>
    private async Task<List<CancelacionVistaRow>> ExportarCancelacionesPorLotesOffsetEnParaleloAsync(
        CancelacionesFiltrosConsulta filtros,
        int totalRegistros,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (totalRegistros + TamanoPaginaExportacionCancelaciones - 1) / TamanoPaginaExportacionCancelaciones;
        var resultadosPorPagina = new List<CancelacionVistaRow>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionCancelaciones,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionCancelaciones;
                var cantidad = Math.Min(TamanoPaginaExportacionCancelaciones, totalRegistros - inicio);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryPorVentana = CancelacionesQueryBuilder.ConstruirQuery(contextPagina, filtros)
                    .Skip(inicio)
                    .Take(cantidad);

                resultadosPorPagina[indicePagina] = await queryPorVentana.ToListAsync(ct);
            });

        return resultadosPorPagina.SelectMany(static pagina => pagina).ToList();
    }

    /// <summary>
    /// Construye los filtros de consulta a partir del request.
    /// Las fechas se normalizan a solo año/mes/día (sin hora): desde = inicio del día, hasta = fin del día inclusive.
    /// </summary>
    private static CancelacionesFiltrosConsulta ConstruirFiltrosConsulta(ReporteCancelacionesFiltrosRequest request)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            var parsedDesde = Formato.StringToDateTime(request.FechaDesde)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            fechaDesde = parsedDesde.Date;
        }

        var fechaHasta = Formato.StringToDateTime(request.FechaHasta)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        var fechaHastaExclusiva = fechaHasta.Date.AddDays(1);

        return new CancelacionesFiltrosConsulta(
            fechaDesde,
            fechaHastaExclusiva,
            ParsearIdsShort(request.GruposProducto),
            ParsearIdsInt(request.Productos),
            ParsearIdsInt(request.Planes),
            ParsearIdsShort(request.Sponsors),
            ParsearIdsShort(request.Vendedores),
            request.TipoCancelacion,
            request.TipoReporte,
            CancelacionesSqlBuilder.ObtenerPatronesIdJson(request.FiltrosDinamicos));
    }

    /// <summary>
    /// Completa CmpPlanProducto cuando viene vacío resolviendo el nombre desde IdPlanProducto.
    /// </summary>
    private async Task CompletarPlanCuandoVacioAsync(
        List<ReporteCancelacionesItemDto> datos,
        CancellationToken cancellationToken)
    {
        if (datos == null || datos.Count == 0)
            return;

        var idsAResolver = datos
            .Where(d => string.IsNullOrWhiteSpace(d.CmpPlanProducto) && d.IdPlanProducto.HasValue)
            .Select(d => d.IdPlanProducto!.Value)
            .Distinct()
            .ToList();

        if (idsAResolver.Count == 0)
            return;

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

    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();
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
