using System.Data;
using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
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
/// Implementación del repositorio de Detalle de Pagos usando Entity Framework Core con Microsoft Fabric.
/// Consulta, exportación y totales: sl_rp_liquidacion_detalle_pago_producto.
/// </summary>
public partial class DetallePagosRepositorio : IDetallePagosRepositorio
{
    /// <summary>Grado de paralelismo por defecto para lotes de exportación (Detalle Pagos y Detalle Pagos Grupales).</summary>
    private const int GradoParalelismoPredeterminadoExportacionDetallePagos = 8;

    /// <summary>Tamaño de lote por defecto (filas por consulta paralela en exportación).</summary>
    private const int TamanoPaginaPredeterminadoExportacionDetallePagos = 2000;

    private const int GradoParalelismoMinimoExportacion = 1;
    private const int GradoParalelismoMaximoExportacionPermitido = 32;
    private const int TamanoPaginaExportacionMinimo = 500;
    private const int TamanoPaginaExportacionMaximo = 10000;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Máximo de lotes concurrentes en exportación y segunda hoja grupales (<see cref="Parallel.ForEachAsync"/>).
    /// No afecta <see cref="ConsultarDetallePagosAsync"/> (una sola consulta Count + página).
    /// </summary>
    private readonly int _gradoParalelismoMaximoExportacionDetallePagos;

    /// <summary>Cantidad de <c>ID_PAGO_CUOTA</c> (o ventana de filas grupales) por lote.</summary>
    private readonly int _tamanoPaginaExportacionDetallePagos;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto, el logger y opciones de exportación desde configuración.
    /// Claves opcionales: <c>Reportes:DetallePagos:GradoParalelismoMaximoExportacion</c> (1–32, predeterminado 8),
    /// <c>Reportes:DetallePagos:TamanoPaginaExportacion</c> (500–10000, predeterminado 2000).
    /// </summary>
    public DetallePagosRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IConfiguration configuracion)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _ = configuracion ?? throw new ArgumentNullException(nameof(configuracion));

        _gradoParalelismoMaximoExportacionDetallePagos = Math.Clamp(
            configuracion.GetValue<int?>("Reportes:DetallePagos:GradoParalelismoMaximoExportacion")
                ?? GradoParalelismoPredeterminadoExportacionDetallePagos,
            GradoParalelismoMinimoExportacion,
            GradoParalelismoMaximoExportacionPermitido);

        _tamanoPaginaExportacionDetallePagos = Math.Clamp(
            configuracion.GetValue<int?>("Reportes:DetallePagos:TamanoPaginaExportacion")
                ?? TamanoPaginaPredeterminadoExportacionDetallePagos,
            TamanoPaginaExportacionMinimo,
            TamanoPaginaExportacionMaximo);
    }

    /// <inheritdoc />
    public async Task<(List<ReporteDetallePagosItemDto> Datos, int TotalRegistros)> ConsultarDetallePagosAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusivaDetallePagos(fechaDesde, fechaHasta);
            var seleccionadoTodos = request.SeleccionadoTodos ?? new List<string>();
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos, seleccionadoTodos);
            var productosEfectivos = request.Productos ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos);
            var planesEfectivos = request.Planes ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes);
            var criterios = new CriteriosQueryLiquidacionDetallePagos
            {
                Sponsors = request.Sponsors,
                GruposProducto = request.GruposProducto,
                Productos = productosEfectivos,
                Planes = planesEfectivos,
                FiltrosZonificacion = filtros,
                FiltrosCompletosRequest = request.FiltrosDinamicos,
                SeleccionadoTodos = seleccionadoTodos
            };
            var query = ConstruirQueryLiquidacion(context, fechaDesde, fechaHastaExclusiva, criterios);

            var totalRegistros = await query.CountAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(x => x.CmpFechaPagada)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = resultados.Select(MapearLiquidacionAItemDto).ToList();
            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar detalle de pagos", ex);
            throw new ErrorOperacionException("Error al consultar detalle de pagos", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ReporteDetallePagosItemDto>> ConsultarDetallePagosParaExportarAsync(
        ReporteDetallePagosExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusivaDetallePagos(fechaDesde, fechaHasta);
            var criterios = CrearCriteriosExportacionDetallePagos(request);

            List<LiquidacionDetallePagoProducto> lista;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var query = ConstruirQueryLiquidacion(contextExport, fechaDesde, fechaHastaExclusiva, criterios);
                var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
                if (totalRegistros == 0)
                    return new List<ReporteDetallePagosItemDto>();

                var hayRegistrosSinIdPagoCuota = await query.AnyAsync(p => p.IdPagoCuota == null, cancellationToken);

                var idsUnicos = (await query
                    .Where(p => p.IdPagoCuota != null)
                    .OrderByDescending(p => p.CmpFechaPagada)
                    .Select(p => p.IdPagoCuota!.Value)
                    .ToListAsync(cancellationToken)).Distinct().ToList();

                var datosPorLotes = idsUnicos.Count > 0
                    ? await ExportarDetallePagosPorLotesEnParaleloAsync(
                        fechaDesde,
                        fechaHastaExclusiva,
                        criterios,
                        idsUnicos,
                        cancellationToken)
                    : new List<LiquidacionDetallePagoProducto>();

                var sinId = hayRegistrosSinIdPagoCuota
                    ? await ConsultarDetallePagosSinIdPagoCuotaParaExportarAsync(
                        fechaDesde,
                        fechaHastaExclusiva,
                        criterios,
                        cancellationToken)
                    : new List<LiquidacionDetallePagoProducto>();

                lista = datosPorLotes.Concat(sinId)
                    .OrderByDescending(p => p.CmpFechaPagada)
                    .ToList();
            }

            return lista.Select(MapearLiquidacionAItemDto).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar detalle de pagos", ex);
            throw new ErrorOperacionException("Error al exportar detalle de pagos", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ReporteDetallePagosTotalesAgregadosDto> ObtenerTotalesDetallePagosAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusivaDetallePagos(fechaDesde, fechaHasta);
            var seleccionadoTodos = request.SeleccionadoTodos ?? new List<string>();
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos, seleccionadoTodos);
            var productosEfectivos = request.Productos ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos);
            var planesEfectivos = request.Planes ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes);
            var criterios = new CriteriosQueryLiquidacionDetallePagos
            {
                Sponsors = request.Sponsors,
                GruposProducto = request.GruposProducto,
                Productos = productosEfectivos,
                Planes = planesEfectivos,
                FiltrosZonificacion = filtros,
                FiltrosCompletosRequest = request.FiltrosDinamicos,
                SeleccionadoTodos = seleccionadoTodos
            };
            var query = ConstruirQueryLiquidacion(context, fechaDesde, fechaHastaExclusiva, criterios);

            var totales = await ObtenerTotalesAgregadosDesdeQueryAsync(query, cancellationToken);
            if (totales == null)
                totales = new ReporteDetallePagosTotalesAgregadosDto();

            var usarRawSql = DebeUsarTotalesRawSql(filtros, request, seleccionadoTodos, productosEfectivos, planesEfectivos);
            if (usarRawSql)
                await AplicarTotalesDesdeRawSqlAsync(context, request, query, totales, fechaDesde, fechaHastaExclusiva, cancellationToken);
            else
                await CompletarImpuestosYPrimaTarjetasAsync(query, totales, cancellationToken);

            return totales;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener totales de detalle de pagos", ex);
            throw new ErrorOperacionException("Error al obtener totales de detalle de pagos", ex);
        }
    }

    /// <summary>
    /// Ejecuta la agregación LINQ (GroupBy + Select) equivalente al SQL de totales (TOT_PER_*, TOT_CTAS_*, TOT_TARJ_*, TOT_DEV_*).
    /// </summary>
    private static async Task<ReporteDetallePagosTotalesAgregadosDto?> ObtenerTotalesAgregadosDesdeQueryAsync(
        IQueryable<LiquidacionDetallePagoProducto> query,
        CancellationToken cancellationToken)
    {
        var cob = DetallePagosTotalesConstantes.EstadoPagoCobrado;
        var dev = DetallePagosTotalesConstantes.EstadoPagoDevolucion;
        var medioC = DetallePagosTotalesConstantes.MedioPagoCuenta;
        var medioT = DetallePagosTotalesConstantes.MedioPagoTarjeta;
        return await query
            .GroupBy(_ => 1)
            .Select(g => new ReporteDetallePagosTotalesAgregadosDto
            {
                TotalRegistros = g.Count(),
                TotalCobrosPeriodoCantidad = g.Count(p => p.IdEstadoDePago == cob && p.IdPagoCuota != null),
                TotalCobrosPeriodoValor = g.Where(p => p.IdEstadoDePago == cob).Sum(p => p.CmpMonto) ?? 0m,
                TotalCobrosCuentasCantidad = g.Sum(p => p.IdEstadoDePago == cob && p.MedioDePago == medioC ? 1 : 0),
                TotalCobrosCuentasValor = g.Where(p => p.IdEstadoDePago == cob && p.MedioDePago == medioC).Sum(p => p.CmpMonto) ?? 0m,
                TotalCobrosTarjetasCantidad = g.Sum(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT ? 1 : 0),
                TotalCobrosTarjetasValor = g.Where(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT).Sum(p => p.CmpMonto) ?? 0m,
                TotalImpuestosCantidad = g.Count(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT
                    && p.CmpValorRetencion != null && p.CmpValorRetencion != 0m),
                TotalDevolucionesCantidad = g.Count(p => p.IdEstadoDePago == dev && p.IdPagoCuota != null),
                TotalDevolucionesValor = -(g.Where(p => p.IdEstadoDePago == dev).Sum(p => p.CmpMonto) ?? 0m)
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Determina si se deben obtener los totales mediante SQL crudo (sin filtros de zonificación ni grupo/producto/plan).
    /// </summary>
    private static bool DebeUsarTotalesRawSql(
        Dictionary<string, JsonElement>? filtros,
        ReporteDetallePagosConsultaRequest request,
        List<string> seleccionadoTodos,
        List<string>? productosEfectivos,
        List<string>? planesEfectivos)
    {
        var gruposProductoEfectivos = request.GruposProducto ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.GrupoProducto, DetallePagosFiltroClavesConstantes.GruposProducto, DetallePagosFiltroClavesConstantes.GrupoProductos);
        var tieneFiltroGrupo = !EstaEnSeleccionadoTodos(seleccionadoTodos, DetallePagosFiltroClavesConstantes.GrupoProducto, DetallePagosFiltroClavesConstantes.GruposProducto, DetallePagosFiltroClavesConstantes.GrupoProductos) && gruposProductoEfectivos != null && gruposProductoEfectivos.Count > 0;
        var tieneFiltroProducto = !EstaEnSeleccionadoTodos(seleccionadoTodos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos) && productosEfectivos != null && productosEfectivos.Count > 0;
        var tieneFiltroPlan = !EstaEnSeleccionadoTodos(seleccionadoTodos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes) && planesEfectivos != null && planesEfectivos.Count > 0;
        var tieneFiltrosProductoGrupoPlan = tieneFiltroGrupo || tieneFiltroProducto || tieneFiltroPlan;
        return (filtros == null || filtros.Count == 0) && !tieneFiltrosProductoGrupoPlan;
    }

    /// <summary>
    /// Completa el DTO de totales con los valores obtenidos por SQL crudo (sin filtros de grupo/producto/plan).
    /// </summary>
    private static async Task AplicarTotalesDesdeRawSqlAsync(
        ReportesDbContext context,
        ReporteDetallePagosConsultaRequest request,
        IQueryable<LiquidacionDetallePagoProducto> query,
        ReporteDetallePagosTotalesAgregadosDto totales,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        CancellationToken cancellationToken)
    {
        var sponsorIds = ObtenerSponsorIdsParaQuery(request.Sponsors);
        var totalesSql = await ObtenerTotalesCompletosRawSqlAsync(context, fechaDesde, fechaHastaExclusiva, sponsorIds, cancellationToken);
        totales.TotalRegistros = await query.CountAsync(cancellationToken);
        totales.TotalCobrosPeriodoCantidad = totalesSql.TotPerNumCob;
        totales.TotalCobrosPeriodoValor = totalesSql.TotPerVal;
        totales.TotalCobrosCuentasCantidad = totalesSql.TotCtasNumCob;
        totales.TotalCobrosCuentasValor = totalesSql.TotCtasVal;
        totales.TotalCobrosTarjetasCantidad = totalesSql.TotTarjNumCob;
        totales.TotalCobrosTarjetasValor = totalesSql.TotTarjVal;
        totales.TotalImpuestosValor = totalesSql.TotImpVal;
        totales.TotalImpuestosCantidad = totalesSql.TotImpNumCob;
        totales.PrimaTotalTarjetasValor = totalesSql.PrimTarTotVal;
        totales.TotalDevolucionesCantidad = totalesSql.TotDevNumCob;
        totales.TotalDevolucionesValor = totalesSql.TotDevVal;
    }

    /// <summary>
    /// Completa impuestos y prima total tarjetas cuando se usan totales por LINQ (con filtros de grupo/producto/plan o zonificación).
    /// </summary>
    private static async Task CompletarImpuestosYPrimaTarjetasAsync(
        IQueryable<LiquidacionDetallePagoProducto> query,
        ReporteDetallePagosTotalesAgregadosDto totales,
        CancellationToken cancellationToken)
    {
        var cob = DetallePagosTotalesConstantes.EstadoPagoCobrado;
        var medioT = DetallePagosTotalesConstantes.MedioPagoTarjeta;
        totales.TotalImpuestosValor = await query
            .Where(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT)
            .SumAsync(
                p => p.CmpValorRetencion.HasValue
                    ? (decimal?)Math.Round(p.CmpValorRetencion.Value, 2)
                    : null,
                cancellationToken) ?? 0m;
        totales.PrimaTotalTarjetasValor = totales.TotalCobrosTarjetasValor - totales.TotalImpuestosValor;
    }

    /// <summary>
    /// Claves que corresponden a zonificación (ID_JSON). Grupo/producto/plan no se envían al helper de ID_JSON.
    /// </summary>
    private static readonly HashSet<string> ClavesZonificacion = new(StringComparer.OrdinalIgnoreCase)
    {
        "zona", "sucursal", "agencia", "region"
    };

    /// <summary>
    /// Indica si alguna de las claves está en la lista SeleccionadoTodos (comparación sin importar mayúsculas).
    /// </summary>
    private static bool EstaEnSeleccionadoTodos(List<string>? seleccionadoTodos, params string[] claves)
    {
        if (seleccionadoTodos == null || seleccionadoTodos.Count == 0) return false;
        var set = seleccionadoTodos.Select(s => s?.Trim()).Where(s => !string.IsNullOrEmpty(s))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return claves.Any(c => set.Contains(c?.Trim() ?? ""));
    }

    /// <summary>
    /// Copia entradas de zonificación desde el request (solo claves en <see cref="ClavesZonificacion"/>).
    /// </summary>
    private static void CopiarFiltrosZonificacionDesdeExistentes(
        Dictionary<string, JsonElement> destino,
        Dictionary<string, JsonElement>? filtrosExistentes,
        List<string>? seleccionadoTodos)
    {
        if (filtrosExistentes == null)
            return;
        foreach (var kv in filtrosExistentes)
        {
            if (!ClavesZonificacion.Contains(kv.Key))
                continue;
            if (EstaEnSeleccionadoTodos(seleccionadoTodos, kv.Key))
                continue;
            destino[kv.Key] = kv.Value;
        }
    }

    /// <summary>
    /// Añade una lista como filtro JSON si tiene elementos y la clave no está en SeleccionadoTodos.
    /// </summary>
    private static void AgregarListaZonificacionSiAplica(
        Dictionary<string, JsonElement> destino,
        List<string>? lista,
        string claveJson,
        List<string>? seleccionadoTodos,
        params string[] clavesSeleccionadoTodos)
    {
        if (lista == null || lista.Count == 0)
            return;
        if (EstaEnSeleccionadoTodos(seleccionadoTodos, clavesSeleccionadoTodos))
            return;
        destino[claveJson] = JsonSerializer.SerializeToElement(lista);
    }

    /// <summary>
    /// Construye el diccionario de filtros dinámicos solo para zonificación (ID_JSON).
    /// Solo se incluyen zona, sucursal, agencia, region; se excluyen grupoProducto, producto, plan.
    /// Se respeta SeleccionadoTodos: no se añade una clave si está en esa lista.
    /// </summary>
    private static Dictionary<string, JsonElement>? BuildFiltrosDinamicos(
        List<string>? zona,
        List<string>? sucursal,
        List<string>? agencia,
        Dictionary<string, JsonElement>? filtrosExistentes,
        List<string>? seleccionadoTodos)
    {
        var dict = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        CopiarFiltrosZonificacionDesdeExistentes(dict, filtrosExistentes, seleccionadoTodos);
        AgregarListaZonificacionSiAplica(dict, zona, "zona", seleccionadoTodos, "zona", "region");
        AgregarListaZonificacionSiAplica(dict, sucursal, "sucursal", seleccionadoTodos, "sucursal");
        AgregarListaZonificacionSiAplica(dict, agencia, "agencia", seleccionadoTodos, "agencia");
        return dict.Count > 0 ? dict : null;
    }

    /// <summary>
    /// Arma criterios de consulta/exportación a partir del request de exportación (misma lógica que antes en un solo lugar).
    /// </summary>
    private static CriteriosQueryLiquidacionDetallePagos CrearCriteriosExportacionDetallePagos(
        ReporteDetallePagosExportarRequest request)
    {
        var seleccionadoTodos = request.SeleccionadoTodos ?? new List<string>();
        var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos, seleccionadoTodos);
        var productosEfectivos = request.Productos ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos);
        var planesEfectivos = request.Planes ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes);
        return new CriteriosQueryLiquidacionDetallePagos
        {
            Sponsors = request.Sponsors,
            GruposProducto = request.GruposProducto,
            Productos = productosEfectivos,
            Planes = planesEfectivos,
            FiltrosZonificacion = filtros,
            FiltrosCompletosRequest = request.FiltrosDinamicos,
            SeleccionadoTodos = seleccionadoTodos
        };
    }

    /// <summary>
    /// Filas sin <c>IdPagoCuota</c> para exportación (mismos filtros y orden por fecha pagada).
    /// </summary>
    private async Task<List<LiquidacionDetallePagoProducto>> ConsultarDetallePagosSinIdPagoCuotaParaExportarAsync(
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        CriteriosQueryLiquidacionDetallePagos criterios,
        CancellationToken cancellationToken)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = ConstruirQueryLiquidacion(context, fechaDesde, fechaHastaExclusiva, criterios);
        return await query
            .Where(p => p.IdPagoCuota == null)
            .OrderByDescending(p => p.CmpFechaPagada)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Materializa la exportación en lotes por <c>ID_PAGO_CUOTA</c> con paralelismo acotado y un contexto por lote.
    /// </summary>
    private async Task<List<LiquidacionDetallePagoProducto>> ExportarDetallePagosPorLotesEnParaleloAsync(
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        CriteriosQueryLiquidacionDetallePagos criterios,
        List<int> idsPagoCuotaOrdenadosUnicos,
        CancellationToken cancellationToken)
    {
        var tamanoPagina = _tamanoPaginaExportacionDetallePagos;
        var numeroPaginas = (idsPagoCuotaOrdenadosUnicos.Count + tamanoPagina - 1) / tamanoPagina;
        var resultadosPorPagina = new List<LiquidacionDetallePagoProducto>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = _gradoParalelismoMaximoExportacionDetallePagos,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * tamanoPagina;
                var cantidad = Math.Min(tamanoPagina, idsPagoCuotaOrdenadosUnicos.Count - inicio);
                var lote = idsPagoCuotaOrdenadosUnicos.GetRange(inicio, cantidad);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryBase = ConstruirQueryLiquidacion(contextPagina, fechaDesde, fechaHastaExclusiva, criterios);
                var queryPorIds = queryBase
                    .Where(p => p.IdPagoCuota != null && lote.Contains(p.IdPagoCuota.Value))
                    .OrderByDescending(p => p.CmpFechaPagada);
                resultadosPorPagina[indicePagina] = await queryPorIds.ToListAsync(ct);
            });

        return resultadosPorPagina.SelectMany(static p => p).ToList();
    }

    /// <summary>
    /// Criterios de filtro para <see cref="ConstruirQueryLiquidacion"/> (≤7 parámetros en la firma).
    /// </summary>
    private readonly struct CriteriosQueryLiquidacionDetallePagos
    {
        internal List<string>? Sponsors { get; init; }
        internal List<string>? GruposProducto { get; init; }
        internal List<string>? Productos { get; init; }
        internal List<string>? Planes { get; init; }
        internal Dictionary<string, JsonElement>? FiltrosZonificacion { get; init; }
        internal Dictionary<string, JsonElement>? FiltrosCompletosRequest { get; init; }
        internal List<string>? SeleccionadoTodos { get; init; }
    }

    /// <summary>
    /// Filtros sobre sl_rp_liquidacion_detalle_pago_producto (CMP_FECHA_PAGADA, ID_SPONSOR, ID_JSON, GRUPO_PRODUCTO, PRODUCTO, PLAN/ID_PLAN).
    /// Igual que en CuotasCobradas y Siniestros: grupo/producto/plan por columna; zonificación vía FiltrosDinamicos sobre ID_JSON.
    /// Se respeta SeleccionadoTodos: no se aplica filtro de sponsor/grupo/producto/plan si está en esa lista.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> ConstruirQueryLiquidacion(
        ReportesDbContext context,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        CriteriosQueryLiquidacionDetallePagos c)
    {
        var query = context.LiquidacionDetallePagoProducto.AsNoTracking().AsQueryable();

        query = query.Where(p => p.CmpFechaPagada != null && p.CmpFechaPagada.Value < fechaHastaExclusiva);

        if (fechaDesde.HasValue)
        {
            query = query.Where(p =>
                p.CmpFechaPagada != null && p.CmpFechaPagada.Value >= fechaDesde.Value);
        }

        if (!EstaEnSeleccionadoTodos(c.SeleccionadoTodos, "sponsor", "sponsors"))
            query = AplicarFiltroSponsorsLiquidacion(query, c.Sponsors);
        var gruposProductoEfectivos = c.GruposProducto ?? ExtraerListaDesdeFiltro(c.FiltrosCompletosRequest, DetallePagosFiltroClavesConstantes.GrupoProducto, DetallePagosFiltroClavesConstantes.GruposProducto, DetallePagosFiltroClavesConstantes.GrupoProductos);
        query = AplicarFiltrosProductoGrupoYPlan(query, gruposProductoEfectivos, c.Productos, c.Planes, c.FiltrosCompletosRequest, c.SeleccionadoTodos);

        query = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, c.FiltrosZonificacion, p => p.IdJson!, null, preferirLike: true);

        return query;
    }

    /// <summary>
    /// Aplica filtros por columnas GRUPO_PRODUCTO, PRODUCTO y PLAN/ID_PLAN.
    /// Igual que CuotasCobradas/Siniestros: Productos y Planes vienen del request (o de FiltrosDinamicos como respaldo).
    /// No se aplica filtro cuando la clave está en SeleccionadoTodos (ej. "Todos" en productos).
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltrosProductoGrupoYPlan(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<string>? gruposProducto,
        List<string>? productos,
        List<string>? planes,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        List<string>? seleccionadoTodos)
    {
        query = AplicarFiltroGrupoProducto(query, gruposProducto, seleccionadoTodos);
        query = AplicarFiltroProducto(query, productos, filtrosDinamicos, seleccionadoTodos);
        query = AplicarFiltroPlan(query, planes, filtrosDinamicos, seleccionadoTodos);
        return query;
    }

    /// <summary>
    /// Separa una lista de valores en IDs numéricos y nombres (cadenas no numéricas).
    /// </summary>
    private static (List<int> ids, List<string> nombres) ParsearValoresAIdsYNombres(List<string> valoresLimpios)
    {
        var ids = new List<int>();
        var nombres = new List<string>();
        foreach (var v in valoresLimpios)
        {
            if (int.TryParse(v, out var id))
                ids.Add(id);
            else
                nombres.Add(v);
        }
        return (ids, nombres);
    }

    /// <summary>
    /// Aplica filtro por grupo de producto (ID o nombre) si no está en SeleccionadoTodos.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltroGrupoProducto(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<string>? gruposProducto,
        List<string>? seleccionadoTodos)
    {
        if (EstaEnSeleccionadoTodos(seleccionadoTodos, DetallePagosFiltroClavesConstantes.GrupoProducto, DetallePagosFiltroClavesConstantes.GruposProducto, DetallePagosFiltroClavesConstantes.GrupoProductos)
            || gruposProducto == null || gruposProducto.Count == 0)
            return query;
        var valoresLimpios = gruposProducto.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToList();
        if (valoresLimpios.Count == 0)
            return query;
        var (ids, nombres) = ParsearValoresAIdsYNombres(valoresLimpios);
        return AplicarFiltroIdsYNombresGrupo(query, ids, nombres);
    }

    /// <summary>
    /// Aplica el filtro de grupo por listas de IDs y/o nombres ya parseados.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltroIdsYNombresGrupo(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<int> ids,
        List<string> nombres)
    {
        if (ids.Count > 0 && nombres.Count > 0)
            return query.Where(p => (p.IdGrupoProducto != null && ids.Contains(p.IdGrupoProducto.Value)) || (p.GrupoProducto != null && nombres.ToHashSet(StringComparer.OrdinalIgnoreCase).Contains(p.GrupoProducto.Trim())));
        if (ids.Count > 0)
            return query.Where(p => p.IdGrupoProducto != null && ids.Contains(p.IdGrupoProducto.Value));
        if (nombres.Count > 0)
        {
            var set = nombres.ToHashSet(StringComparer.OrdinalIgnoreCase);
            return query.Where(p => p.GrupoProducto != null && set.Contains(p.GrupoProducto.Trim()));
        }
        return query;
    }

    /// <summary>
    /// Aplica filtro por producto (request o FiltrosDinamicos) si no está en SeleccionadoTodos.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltroProducto(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<string>? productos,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        List<string>? seleccionadoTodos)
    {
        if (EstaEnSeleccionadoTodos(seleccionadoTodos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos))
            return query;
        var lista = productos ?? ExtraerListaDesdeFiltro(filtrosDinamicos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos);
        if (lista == null || lista.Count == 0)
            return query;
        var valoresLimpios = lista.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToList();
        if (valoresLimpios.Count == 0)
            return query;
        var (ids, nombres) = ParsearValoresAIdsYNombres(valoresLimpios);
        return AplicarFiltroIdsYNombresProducto(query, ids, nombres);
    }

    /// <summary>
    /// Aplica el filtro de producto por listas de IDs y/o nombres ya parseados.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltroIdsYNombresProducto(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<int> ids,
        List<string> nombres)
    {
        if (ids.Count > 0 && nombres.Count > 0)
            return query.Where(p => (p.IdProducto != null && ids.Contains(p.IdProducto.Value)) || (p.Producto != null && nombres.ToHashSet(StringComparer.OrdinalIgnoreCase).Contains(p.Producto.Trim())));
        if (ids.Count > 0)
            return query.Where(p => p.IdProducto != null && ids.Contains(p.IdProducto.Value));
        if (nombres.Count > 0)
        {
            var set = nombres.ToHashSet(StringComparer.OrdinalIgnoreCase);
            return query.Where(p => p.Producto != null && set.Contains(p.Producto.Trim()));
        }
        return query;
    }

    /// <summary>
    /// Aplica filtro por plan (request o FiltrosDinamicos) si no está en SeleccionadoTodos.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltroPlan(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<string>? planes,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        List<string>? seleccionadoTodos)
    {
        if (EstaEnSeleccionadoTodos(seleccionadoTodos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes))
            return query;
        var lista = planes ?? ExtraerListaDesdeFiltro(filtrosDinamicos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes);
        if (lista == null || lista.Count == 0)
            return query;
        var valoresLimpios = lista.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToList();
        if (valoresLimpios.Count == 0)
            return query;
        var (ids, nombres) = ParsearValoresAIdsYNombres(valoresLimpios);
        return AplicarFiltroIdsYNombresPlan(query, ids, nombres);
    }

    /// <summary>
    /// Aplica el filtro de plan por listas de IDs y/o nombres ya parseados.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltroIdsYNombresPlan(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<int> ids,
        List<string> nombres)
    {
        if (ids.Count > 0 && nombres.Count > 0)
            return query.Where(p => (p.IdPlan != null && ids.Contains(p.IdPlan.Value)) || (p.Plan != null && nombres.ToHashSet(StringComparer.OrdinalIgnoreCase).Contains(p.Plan.Trim())));
        if (ids.Count > 0)
            return query.Where(p => p.IdPlan != null && ids.Contains(p.IdPlan.Value));
        if (nombres.Count > 0)
        {
            var set = nombres.ToHashSet(StringComparer.OrdinalIgnoreCase);
            return query.Where(p => p.Plan != null && set.Contains(p.Plan.Trim()));
        }
        return query;
    }

    /// <summary>
    /// Extrae una lista de cadenas desde el diccionario de filtros, probando las claves indicadas (orden de prioridad).
    /// Retorna null si el diccionario es null o está vacío.
    /// </summary>
    private static List<string>? ExtraerListaDesdeFiltro(
        Dictionary<string, JsonElement>? filtrosDinamicos,
        params string[] claves)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return null;
        foreach (var clave in claves)
        {
            var key = filtrosDinamicos.Keys.FirstOrDefault(k => string.Equals(k, clave, StringComparison.OrdinalIgnoreCase));
            if (key == null)
                continue;
            if (!filtrosDinamicos.TryGetValue(key, out var element))
                continue;
            var lista = ExtraerListaDesdeJsonElement(element);
            if (lista != null && lista.Count > 0)
                return lista;
        }
        return null;
    }

    /// <summary>
    /// Convierte un <see cref="JsonElement"/> a cadena si es String o Number; en caso contrario devuelve null.
    /// </summary>
    private static string? ObtenerCadenaDesdeJsonElement(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.String)
            return e.GetString();
        if (e.ValueKind == JsonValueKind.Number)
            return e.GetInt32().ToString();
        return null;
    }

    private static List<string>? ExtraerListaDesdeJsonElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => new List<string> { element.GetString() ?? string.Empty },
            JsonValueKind.Number => new List<string> { element.GetInt32().ToString() },
            JsonValueKind.Array => element.GetArrayLength() == 0 ? null : element.EnumerateArray()
                .Select(ObtenerCadenaDesdeJsonElement)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!)
                .ToList(),
            _ => null
        };
    }

    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltroSponsorsLiquidacion(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return query;

        var ids = sponsors
            .Where(s => !string.IsNullOrWhiteSpace(s) && short.TryParse(s.Trim(), out _))
            .Select(s => short.Parse(s!.Trim()))
            .Distinct()
            .ToList();

        if (ids.Count == 0)
            return query;

        return query.Where(p => p.IdSponsor != null && ids.Contains(p.IdSponsor.Value));
    }

    /// <summary>
    /// Mapea una fila de liquidación al DTO del reporte (misma semántica que el SELECT de negocio sobre PAG).
    /// </summary>
    private static ReporteDetallePagosItemDto MapearLiquidacionAItemDto(LiquidacionDetallePagoProducto p)
    {
        var medioTarjeta = DetallePagosTotalesConstantes.MedioPagoTarjeta;
        return new ReporteDetallePagosItemDto
        {
            IdPagoCuota = p.IdPagoCuota,
            IdPlanProducto = p.IdPlan,
            IdSponsor = p.IdSponsor,
            Sponsor = p.Sponsor,
            NumeroPoliza = p.NumeroPoliza,
            NumeroCertificado = p.NumeroCertificado,
            TipoIdentificacion = p.TipoIdentificacion,
            NumeroIdentificacion = p.NumeroIdentificacion,
            NombresTitular = p.NombresCliente,
            Producto = p.Producto,
            Plan = p.Plan,
            TipoCuenta = p.TipoCuenta,
            PrimaTotal = p.CmpMonto,
            ImpuestoRetenido = CalcularImpuestoRetenidoLiquidacion(p.CmpValorRetencion),
            PrimaNeta = CalcularPrimaNetaLiquidacion(p.CmpMonto, p.CmpValorRetencion),
            CobroTarjeta = string.Equals(p.MedioDePago, medioTarjeta, StringComparison.OrdinalIgnoreCase)
                ? (p.CmpMontoTarifa ?? 0m)
                : 0m,
            FechaEfectivaPago = p.CmpFechaPagada != null ? Formato.DateToString(p.CmpFechaPagada) : null,
            FechaCobertura = p.FechaVigencia != null ? Formato.DateToString(p.FechaVigencia) : null,
            FechaRealPrimerPago = p.PrimerPago != null ? Formato.DateToString(p.PrimerPago) : null,
            IdJson = p.IdJson,
            DescripcionJson = p.DescripcionJson,
            IdSucursal = p.IdSucursal,
            GrupoProducto = p.GrupoProducto,
            IdEstadoDePago = MapearIdEstadoDePagoACorto(p.IdEstadoDePago)
        };
    }

    /// <summary>
    /// CASE WHEN CMP_VALOR_RETENCION = 0 THEN 0 ELSE CMP_VALOR_RETENCION END (NULL se mantiene).
    /// </summary>
    private static decimal? CalcularImpuestoRetenidoLiquidacion(decimal? cmpValorRetencion)
    {
        if (cmpValorRetencion == null)
            return null;
        return cmpValorRetencion.Value == 0m ? 0m : cmpValorRetencion.Value;
    }

    /// <summary>
    /// (CMP_MONTO - CMP_VALOR_RETENCION); si alguno es NULL el resultado es NULL (comportamiento típico en SQL).
    /// </summary>
    private static decimal? CalcularPrimaNetaLiquidacion(decimal? cmpMonto, decimal? cmpValorRetencion)
    {
        if (cmpMonto == null || cmpValorRetencion == null)
            return null;
        return cmpMonto.Value - cmpValorRetencion.Value;
    }

    /// <summary>
    /// Obtiene los IDs de sponsor (short) para usar en la consulta, mismo criterio que <see cref="AplicarFiltroSponsorsLiquidacion"/>.
    /// </summary>
    private static List<short> ObtenerSponsorIdsParaQuery(List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return new List<short>();
        return sponsors
            .Where(s => !string.IsNullOrWhiteSpace(s) && short.TryParse(s.Trim(), out _))
            .Select(s => short.Parse(s!.Trim()))
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Resultado del SELECT completo del script de referencia (mismas columnas y expresiones) para mapear al DTO.
    /// </summary>
    private sealed record TotalesDetallePagosSql(
        int TotPerNumCob,
        decimal TotPerVal,
        int TotCtasNumCob,
        decimal TotCtasVal,
        int TotTarjNumCob,
        decimal TotTarjVal,
        decimal TotImpVal,
        decimal PrimTarTotVal,
        int TotDevNumCob,
        decimal TotDevVal,
        int TotImpNumCob);

    /// <summary>
    /// Constante con el SELECT de totales para el SQL crudo (TOT_PER_*, TOT_CTAS_*, TOT_TARJ_*, etc.).
    /// </summary>
    private static readonly string SelectTotalesDetallePagosCompleto =
        "SELECT " +
        "COUNT(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN PAG.ID_PAGO_CUOTA END) AS TOT_PER_NUM_COB, " +
        "ISNULL(SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN PAG.CMP_MONTO END), 0) AS TOT_PER_VAL, " +
        "SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'C' THEN 1 ELSE 0 END END) AS TOT_CTAS_NUM_COB, " +
        "ISNULL(SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'C' THEN PAG.CMP_MONTO ELSE 0 END END), 0) AS TOT_CTAS_VAL, " +
        "SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T' THEN 1 ELSE 0 END END) AS TOT_TARJ_NUM_COB, " +
        "ISNULL(SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T' THEN PAG.CMP_MONTO ELSE 0 END END), 0) AS TOT_TARJ_VAL, " +
        "ISNULL(SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T' THEN ROUND(CAST(PAG.CMP_VALOR_RETENCION AS DECIMAL(18, 4)), 2) ELSE 0 END END), 0) AS TOT_IMP_VAL, " +
        "ISNULL(SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T' THEN PAG.CMP_MONTO ELSE 0 END END), 0) " +
        "- ISNULL(SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 THEN CASE WHEN PAG.MEDIO_DE_PAGO = 'T' THEN ROUND(CAST(PAG.CMP_VALOR_RETENCION AS DECIMAL(18, 4)), 2) ELSE 0 END END), 0) AS PRIM_TAR_TOT_VAL, " +
        "COUNT(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 64 THEN PAG.ID_PAGO_CUOTA END) AS TOT_DEV_NUM_COB, " +
        "COALESCE(-SUM(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 64 THEN PAG.CMP_MONTO END), 0) AS TOT_DEV_VAL, " +
        "COUNT(CASE WHEN PAG.ID_ESTADO_DE_PAGO = 6 AND PAG.MEDIO_DE_PAGO = 'T' AND PAG.CMP_VALOR_RETENCION IS NOT NULL AND PAG.CMP_VALOR_RETENCION <> 0 THEN 1 END) AS TOT_IMP_NUM_COB " +
        "FROM sl_rp_liquidacion_detalle_pago_producto AS PAG WHERE PAG.CMP_FECHA_PAGADA IS NOT NULL AND ";

    /// <summary>
    /// Construye la sentencia SQL y el array de parámetros para el query de totales crudo (fechas + opcional ID_SPONSOR IN).
    /// </summary>
    private static (string Sql, object[] Parametros) ConstruirSqlYParametrosTotalesRawSql(
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        List<short> sponsorIds,
        bool tieneFiltroSponsor)
    {
        var indiceInicioSponsor = fechaDesde.HasValue ? 2 : 1;
        var inClause = tieneFiltroSponsor
            ? string.Join(", ", sponsorIds.Select((_, i) => "@p" + (i + indiceInicioSponsor)))
            : string.Empty;
        var sufijoSponsor = tieneFiltroSponsor ? " AND PAG.ID_SPONSOR IN (" + inClause + ")" : string.Empty;

        if (fechaDesde.HasValue)
        {
            var sql = SelectTotalesDetallePagosCompleto + "PAG.CMP_FECHA_PAGADA >= @p0 AND PAG.CMP_FECHA_PAGADA < @p1" + sufijoSponsor;
            var parametros = tieneFiltroSponsor
                ? new object[] { fechaDesde.Value.Date, fechaHastaExclusiva.Date }.Concat(sponsorIds.Cast<object>()).ToArray()
                : new object[] { fechaDesde.Value.Date, fechaHastaExclusiva.Date };
            return (sql, parametros);
        }

        var sqlSoloHasta = SelectTotalesDetallePagosCompleto + "PAG.CMP_FECHA_PAGADA < @p0" + sufijoSponsor;
        var parametrosSoloHasta = tieneFiltroSponsor
            ? new object[] { fechaHastaExclusiva.Date }.Concat(sponsorIds.Cast<object>()).ToArray()
            : new object[] { fechaHastaExclusiva.Date };
        return (sqlSoloHasta, parametrosSoloHasta);
    }

    /// <summary>
    /// Ejecuta en la base el SELECT completo del script de referencia (TOT_PER_*, TOT_CTAS_*, TOT_TARJ_*, TOT_IMP_*, PRIM_TAR_TOT_VAL, TOT_DEV_*)
    /// con el mismo WHERE (fechas, ID_SPONSOR IN). Solo se usa cuando no hay filtros dinámicos para que los totales coincidan con Fabric.
    /// </summary>
    private static async Task<TotalesDetallePagosSql> ObtenerTotalesCompletosRawSqlAsync(
        ReportesDbContext context,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        List<short> sponsorIds,
        CancellationToken cancellationToken)
    {
        sponsorIds ??= new List<short>();
        var tieneFiltroSponsor = sponsorIds.Count > 0;
        var (sql, parametros) = ConstruirSqlYParametrosTotalesRawSql(fechaDesde, fechaHastaExclusiva, sponsorIds, tieneFiltroSponsor);

        var conn = context.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AgregarParametrosDetallePagos(cmd, parametros);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return new TotalesDetallePagosSql(0, 0m, 0, 0m, 0, 0m, 0m, 0m, 0, 0m, 0);

        int ToInt(int ord) => reader.IsDBNull(ord) ? 0 : Convert.ToInt32(reader.GetValue(ord));
        decimal ToDec(int ord) => reader.IsDBNull(ord) ? 0m : Convert.ToDecimal(reader.GetValue(ord));
        return new TotalesDetallePagosSql(
            ToInt(0), ToDec(1), ToInt(2), ToDec(3), ToInt(4), ToDec(5), ToDec(6), ToDec(7), ToInt(8), ToDec(9), ToInt(10));
    }

    private static void AgregarParametrosDetallePagos(DbCommand cmd, object[] parametros)
    {
        if (parametros == null) return;
        for (var i = 0; i < parametros.Length; i++)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = "@p" + i;
            p.Value = parametros[i] ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }

    private static short? MapearIdEstadoDePagoACorto(int? idEstadoDePago)
    {
        if (idEstadoDePago == null)
            return null;
        var v = idEstadoDePago.Value;
        return v >= short.MinValue && v <= short.MaxValue ? (short)v : null;
    }
}
