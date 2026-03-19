using System.Data;
using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Detalle de Pagos usando Entity Framework Core con Microsoft Fabric.
/// Consulta, exportación y totales: sl_rp_liquidacion_detalle_pago_producto.
/// </summary>
public class DetallePagosRepositorio : IDetallePagosRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ILogger<DetallePagosRepositorio> _logger;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y los loggers.
    /// </summary>
    public DetallePagosRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        ILogger<DetallePagosRepositorio> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            var productosEfectivos = request.Productos ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, "producto", "productos");
            var planesEfectivos = request.Planes ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, "plan", "planes");
            var query = ConstruirQueryLiquidacion(
                context, fechaDesde, fechaHastaExclusiva, request.Sponsors, request.GruposProducto, productosEfectivos, planesEfectivos, filtros, request.FiltrosDinamicos, seleccionadoTodos);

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
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusivaDetallePagos(fechaDesde, fechaHasta);
            var seleccionadoTodos = request.SeleccionadoTodos ?? new List<string>();
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos, seleccionadoTodos);
            var productosEfectivos = request.Productos ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, "producto", "productos");
            var planesEfectivos = request.Planes ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, "plan", "planes");
            var query = ConstruirQueryLiquidacion(
                context, fechaDesde, fechaHastaExclusiva, request.Sponsors, request.GruposProducto, productosEfectivos, planesEfectivos, filtros, request.FiltrosDinamicos, seleccionadoTodos);

            var totalCoincidentes = await query.CountAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(x => x.CmpFechaPagada)
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "[DetallePagos:Exportar] FilasCargadasParaExcel={FilasCargadas} (coinciden con TotalRegistros si no hay cambios concurrentes)",
                resultados.Count);

            return resultados.Select(MapearLiquidacionAItemDto).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar detalle de pagos", ex);
            throw new ErrorOperacionException("Error al exportar detalle de pagos", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ReporteDetallePagosTotalesDto> ObtenerTotalesDetallePagosAsync(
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
            var productosEfectivos = request.Productos ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, "producto", "productos");
            var planesEfectivos = request.Planes ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, "plan", "planes");
            var query = ConstruirQueryLiquidacion(
                context, fechaDesde, fechaHastaExclusiva, request.Sponsors, request.GruposProducto, productosEfectivos, planesEfectivos, filtros, request.FiltrosDinamicos, seleccionadoTodos);

            // Misma semántica que el SQL: GroupBy(x => 1) + Select con CASE/SUM/COUNT equivalentes.
            // TOT_PER_NUM_COB = COUNT(CASE WHEN 6 THEN ID_PAGO_CUOTA END); SUM con (decimal?) para que NULL no cuente como 0.
            var cob = DetallePagosTotalesConstantes.EstadoPagoCobrado;
            var dev = DetallePagosTotalesConstantes.EstadoPagoDevolucion;
            var medioC = DetallePagosTotalesConstantes.MedioPagoCuenta;
            var medioT = DetallePagosTotalesConstantes.MedioPagoTarjeta;

            var totales = await query
                .GroupBy(_ => 1)
                .Select(g => new ReporteDetallePagosTotalesDto
                {
                    TotalRegistros = g.Count(),
                    TotalCobrosPeriodoCantidad = g.Count(p => p.IdEstadoDePago == cob && p.IdPagoCuota != null),
                    TotalCobrosPeriodoValor = g.Where(p => p.IdEstadoDePago == cob).Sum(p => (decimal?)p.CmpMonto) ?? 0m,
                    TotalCobrosCuentasCantidad = g.Sum(p => p.IdEstadoDePago == cob && p.MedioDePago == medioC ? 1 : 0),
                    TotalCobrosCuentasValor = g.Where(p => p.IdEstadoDePago == cob && p.MedioDePago == medioC).Sum(p => (decimal?)p.CmpMonto) ?? 0m,
                    TotalCobrosTarjetasCantidad = g.Sum(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT ? 1 : 0),
                    TotalCobrosTarjetasValor = g.Where(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT).Sum(p => (decimal?)p.CmpMonto) ?? 0m,
                    TotalImpuestosCantidad = g.Count(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT
                        && p.CmpValorRetencion != null && p.CmpValorRetencion != 0m),
                    TotalDevolucionesCantidad = g.Count(p => p.IdEstadoDePago == dev && p.IdPagoCuota != null),
                    TotalDevolucionesValor = -(g.Where(p => p.IdEstadoDePago == dev).Sum(p => (decimal?)p.CmpMonto) ?? 0m)
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (totales == null)
                totales = new ReporteDetallePagosTotalesDto();

            // Solo usar SQL crudo cuando no hay filtros de zonificación NI de grupo/producto/plan (el SQL crudo no aplica estos últimos).
            var gruposProductoEfectivos = request.GruposProducto ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, "grupoProducto", "gruposProducto", "grupoProductos");
            var tieneFiltroGrupo = !EstaEnSeleccionadoTodos(seleccionadoTodos, "grupoProducto", "gruposProducto", "grupoProductos") && gruposProductoEfectivos != null && gruposProductoEfectivos.Count > 0;
            var tieneFiltroProducto = !EstaEnSeleccionadoTodos(seleccionadoTodos, "producto", "productos") && productosEfectivos != null && productosEfectivos.Count > 0;
            var tieneFiltroPlan = !EstaEnSeleccionadoTodos(seleccionadoTodos, "plan", "planes") && planesEfectivos != null && planesEfectivos.Count > 0;
            var tieneFiltrosProductoGrupoPlan = tieneFiltroGrupo || tieneFiltroProducto || tieneFiltroPlan;
            var usarRawSql = (filtros == null || filtros.Count == 0) && !tieneFiltrosProductoGrupoPlan;

            if (usarRawSql)
            {
                var sponsorIds = ObtenerSponsorIdsParaQuery(request.Sponsors);
                var totalesSql = await ObtenerTotalesCompletosRawSqlAsync(
                    context, fechaDesde, fechaHastaExclusiva, sponsorIds, cancellationToken);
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
            else
            {
                totales.TotalImpuestosValor = await query
                    .Where(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT)
                    .SumAsync(
                        p => p.CmpValorRetencion.HasValue
                            ? (decimal?)Math.Round(p.CmpValorRetencion.Value, 2)
                            : null,
                        cancellationToken) ?? 0m;
                totales.PrimaTotalTarjetasValor = totales.TotalCobrosTarjetasValor - totales.TotalImpuestosValor;
            }

            _logger.LogInformation(
                "[DetallePagos:Totales] CobrosPeriodoCnt={CobPerCnt} CobrosPeriodoVal={CobPerVal} TarjCnt={TarjCnt} TarjVal={TarjVal} ImpVal={ImpVal} PrimaTarjVal={PrimaTarj} DevCnt={DevCnt} DevVal={DevVal}",
                totales.TotalCobrosPeriodoCantidad,
                totales.TotalCobrosPeriodoValor,
                totales.TotalCobrosTarjetasCantidad,
                totales.TotalCobrosTarjetasValor,
                totales.TotalImpuestosValor,
                totales.PrimaTotalTarjetasValor,
                totales.TotalDevolucionesCantidad,
                totales.TotalDevolucionesValor);

            return totales;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener totales de detalle de pagos", ex);
            throw new ErrorOperacionException("Error al obtener totales de detalle de pagos", ex);
        }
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

        if (filtrosExistentes != null)
        {
            foreach (var kv in filtrosExistentes)
            {
                if (!ClavesZonificacion.Contains(kv.Key)) continue;
                if (EstaEnSeleccionadoTodos(seleccionadoTodos, kv.Key)) continue;
                dict[kv.Key] = kv.Value;
            }
        }

        if (zona != null && zona.Count > 0 && !EstaEnSeleccionadoTodos(seleccionadoTodos, "zona", "region"))
            dict["zona"] = JsonSerializer.SerializeToElement(zona);
        if (sucursal != null && sucursal.Count > 0 && !EstaEnSeleccionadoTodos(seleccionadoTodos, "sucursal"))
            dict["sucursal"] = JsonSerializer.SerializeToElement(sucursal);
        if (agencia != null && agencia.Count > 0 && !EstaEnSeleccionadoTodos(seleccionadoTodos, "agencia"))
            dict["agencia"] = JsonSerializer.SerializeToElement(agencia);

        return dict.Count > 0 ? dict : null;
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
        List<string>? sponsors,
        List<string>? gruposProducto,
        List<string>? productos,
        List<string>? planes,
        Dictionary<string, JsonElement>? filtrosZonificacion,
        Dictionary<string, JsonElement>? filtrosCompletosRequest,
        List<string>? seleccionadoTodos)
    {
        var query = context.LiquidacionDetallePagoProducto.AsNoTracking().AsQueryable();

        query = query.Where(p => p.CmpFechaPagada != null && p.CmpFechaPagada.Value < fechaHastaExclusiva);

        if (fechaDesde.HasValue)
        {
            query = query.Where(p =>
                p.CmpFechaPagada != null && p.CmpFechaPagada.Value >= fechaDesde.Value);
        }

        if (!EstaEnSeleccionadoTodos(seleccionadoTodos, "sponsor", "sponsors"))
            query = AplicarFiltroSponsorsLiquidacion(query, sponsors);
        // El front puede enviar grupoProducto (singular) en FiltrosDinamicos; usarlo si GruposProducto viene null.
        var gruposProductoEfectivos = gruposProducto ?? ExtraerListaDesdeFiltro(filtrosCompletosRequest, "grupoProducto", "gruposProducto", "grupoProductos");
        query = AplicarFiltrosProductoGrupoYPlan(query, gruposProductoEfectivos, productos, planes, filtrosCompletosRequest, seleccionadoTodos);

        // LIKE sobre ID_JSON (zonificación: zona, sucursal, agencia).
        query = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosZonificacion, p => p.IdJson!, null, preferirLike: true);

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
        // Grupo de producto: el front suele enviar IDs (ej. ["46", "39", "3"]); soportar ID_GRUPO_PRODUCTO y nombre.
        if (!EstaEnSeleccionadoTodos(seleccionadoTodos, "grupoProducto", "gruposProducto", "grupoProductos")
            && gruposProducto != null && gruposProducto.Count > 0)
        {
            var valoresLimpios = gruposProducto.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToList();
            if (valoresLimpios.Count > 0)
            {
                var idsGrupo = new List<int>();
                var nombresGrupo = new List<string>();
                foreach (var v in valoresLimpios)
                {
                    if (int.TryParse(v, out var id))
                        idsGrupo.Add(id);
                    else
                        nombresGrupo.Add(v);
                }
                if (idsGrupo.Count > 0 && nombresGrupo.Count > 0)
                    query = query.Where(p => (p.IdGrupoProducto != null && idsGrupo.Contains(p.IdGrupoProducto.Value)) || (p.GrupoProducto != null && nombresGrupo.ToHashSet(StringComparer.OrdinalIgnoreCase).Contains(p.GrupoProducto.Trim())));
                else if (idsGrupo.Count > 0)
                    query = query.Where(p => p.IdGrupoProducto != null && idsGrupo.Contains(p.IdGrupoProducto.Value));
                else if (nombresGrupo.Count > 0)
                {
                    var setGrupo = nombresGrupo.ToHashSet(StringComparer.OrdinalIgnoreCase);
                    query = query.Where(p => p.GrupoProducto != null && setGrupo.Contains(p.GrupoProducto.Trim()));
                }
            }
        }

        // Productos: request.Productos tiene prioridad (como en CuotasCobradas/Siniestros); si no, FiltrosDinamicos.
        if (!EstaEnSeleccionadoTodos(seleccionadoTodos, "producto", "productos"))
        {
            var listaProducto = productos ?? ExtraerListaDesdeFiltro(filtrosDinamicos, "producto", "productos");
            if (listaProducto != null && listaProducto.Count > 0)
            {
                var valoresLimpios = listaProducto.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToList();
                if (valoresLimpios.Count > 0)
                {
                    var idsProducto = new List<int>();
                    var nombresProducto = new List<string>();
                    foreach (var v in valoresLimpios)
                    {
                        if (int.TryParse(v, out var id))
                            idsProducto.Add(id);
                        else
                            nombresProducto.Add(v);
                    }
                    if (idsProducto.Count > 0 && nombresProducto.Count > 0)
                        query = query.Where(p => (p.IdProducto != null && idsProducto.Contains(p.IdProducto.Value)) || (p.Producto != null && nombresProducto.ToHashSet(StringComparer.OrdinalIgnoreCase).Contains(p.Producto.Trim())));
                    else if (idsProducto.Count > 0)
                        query = query.Where(p => p.IdProducto != null && idsProducto.Contains(p.IdProducto.Value));
                    else if (nombresProducto.Count > 0)
                    {
                        var setProducto = nombresProducto.ToHashSet(StringComparer.OrdinalIgnoreCase);
                        query = query.Where(p => p.Producto != null && setProducto.Contains(p.Producto.Trim()));
                    }
                }
            }
        }

        // Planes: request.Planes tiene prioridad; si no, FiltrosDinamicos.
        if (!EstaEnSeleccionadoTodos(seleccionadoTodos, "plan", "planes"))
        {
            var listaPlan = planes ?? ExtraerListaDesdeFiltro(filtrosDinamicos, "plan", "planes");
            if (listaPlan != null && listaPlan.Count > 0)
            {
                var valoresLimpios = listaPlan.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToList();
            if (valoresLimpios.Count > 0)
            {
                var idsPlan = new List<int>();
                var nombresPlan = new List<string>();
                foreach (var v in valoresLimpios)
                {
                    if (int.TryParse(v, out var id))
                        idsPlan.Add(id);
                    else
                        nombresPlan.Add(v);
                }
                if (idsPlan.Count > 0 && nombresPlan.Count > 0)
                    query = query.Where(p => (p.IdPlan != null && idsPlan.Contains(p.IdPlan.Value)) || (p.Plan != null && nombresPlan.Contains(p.Plan.Trim())));
                else if (idsPlan.Count > 0)
                    query = query.Where(p => p.IdPlan != null && idsPlan.Contains(p.IdPlan.Value));
                else if (nombresPlan.Count > 0)
                {
                    var setPlan = nombresPlan.ToHashSet(StringComparer.OrdinalIgnoreCase);
                    query = query.Where(p => p.Plan != null && setPlan.Contains(p.Plan.Trim()));
                }
            }
            }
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

    private static List<string>? ExtraerListaDesdeJsonElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => new List<string> { element.GetString() ?? string.Empty },
            JsonValueKind.Number => new List<string> { element.GetInt32().ToString() },
            JsonValueKind.Array => element.GetArrayLength() == 0 ? null : element.EnumerateArray()
                .Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : e.ValueKind == JsonValueKind.Number ? e.GetInt32().ToString() : null)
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
            CobroTarjeta = p.MedioDePago != null && p.MedioDePago.ToUpper() == medioTarjeta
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
        var inClause = tieneFiltroSponsor
            ? string.Join(", ", sponsorIds.Select((_, i) => "@p" + (fechaDesde.HasValue ? i + 2 : i + 1)))
            : string.Empty;
        var sufijoSponsor = tieneFiltroSponsor ? " AND PAG.ID_SPONSOR IN (" + inClause + ")" : string.Empty;
        const string selectCompleto =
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
        string sql;
        object[] parametros;
        if (fechaDesde.HasValue)
        {
            sql = selectCompleto + "PAG.CMP_FECHA_PAGADA >= @p0 AND PAG.CMP_FECHA_PAGADA < @p1" + sufijoSponsor;
            parametros = tieneFiltroSponsor
                ? new object[] { fechaDesde.Value.Date, fechaHastaExclusiva.Date }.Concat(sponsorIds.Cast<object>()).ToArray()
                : new object[] { fechaDesde.Value.Date, fechaHastaExclusiva.Date };
        }
        else
        {
            sql = selectCompleto + "PAG.CMP_FECHA_PAGADA < @p0" + sufijoSponsor;
            parametros = tieneFiltroSponsor
                ? new object[] { fechaHastaExclusiva.Date }.Concat(sponsorIds.Cast<object>()).ToArray()
                : new object[] { fechaHastaExclusiva.Date };
        }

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
