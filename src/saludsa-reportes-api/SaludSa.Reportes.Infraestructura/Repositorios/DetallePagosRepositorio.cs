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
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos);
            var query = ConstruirQueryLiquidacion(
                context, fechaDesde, fechaHastaExclusiva, request.Sponsors, request.GruposProducto, filtros);

            var totalRegistros = await query.CountAsync(cancellationToken);
            LogConsolaCriteriosDetallePagos(
                "Consultar",
                totalRegistros,
                fechaDesde,
                fechaHasta,
                fechaHastaExclusiva,
                request.Sponsors,
                request.Zona,
                request.Sucursal,
                request.Agencia,
                filtros);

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
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos);
            var query = ConstruirQueryLiquidacion(
                context, fechaDesde, fechaHastaExclusiva, request.Sponsors, request.GruposProducto, filtros);

            var totalCoincidentes = await query.CountAsync(cancellationToken);
            LogConsolaCriteriosDetallePagos(
                "Exportar",
                totalCoincidentes,
                fechaDesde,
                fechaHasta,
                fechaHastaExclusiva,
                request.Sponsors,
                request.Zona,
                request.Sucursal,
                request.Agencia,
                filtros);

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
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos);
            var query = ConstruirQueryLiquidacion(
                context, fechaDesde, fechaHastaExclusiva, request.Sponsors, request.GruposProducto, filtros);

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

            if (filtros == null || filtros.Count == 0)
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

            LogConsolaCriteriosDetallePagos(
                "Totales",
                totales.TotalRegistros,
                fechaDesde,
                fechaHasta,
                fechaHastaExclusiva,
                request.Sponsors,
                request.Zona,
                request.Sucursal,
                request.Agencia,
                filtros);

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
    /// Escribe en consola (vía <see cref="ILogger{TCategoryName}"/> nivel Information) los criterios aplicados
    /// para comparar con Fabric: fechas ISO, sponsors, zonificación y claves de filtros dinámicos sobre <c>ID_JSON</c>.
    /// </summary>
    /// <param name="origen">Etiqueta: Consultar, Totales o Exportar.</param>
    /// <param name="totalRegistros">Filas que cumplen el <c>WHERE</c> antes de paginar o agregar.</param>
    private void LogConsolaCriteriosDetallePagos(
        string origen,
        int totalRegistros,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        DateTime fechaHastaExclusiva,
        List<string>? sponsors,
        List<string>? zona,
        List<string>? sucursal,
        List<string>? agencia,
        IReadOnlyDictionary<string, JsonElement>? filtros)
    {
        var clavesFiltros = filtros == null || filtros.Count == 0
            ? "(ninguna)"
            : string.Join(", ", filtros.Keys);
        _logger.LogInformation(
            "[DetallePagos:{Origen}] TotalRegistros={TotalRegistros} | FechaDesde={FechaDesde} | FechaHastaDiaCalendario={FechaHastaDia} | FechaHastaExclusiva={FechaHastaExcl} | Sponsors={Sponsors} | Zona={Zona} | Sucursal={Sucursal} | Agencia={Agencia} | FiltrosDinamicosClaves=[{FiltrosClaves}]",
            origen,
            totalRegistros,
            fechaDesde.HasValue ? Formato.DateToIsoDateString(fechaDesde.Value) : "(null)",
            Formato.DateToIsoDateString(fechaHasta),
            Formato.DateToIsoDateString(fechaHastaExclusiva),
            sponsors == null ? "(null)" : string.Join(", ", sponsors),
            zona == null ? "(null)" : string.Join(", ", zona),
            sucursal == null ? "(null)" : string.Join(", ", sucursal),
            agencia == null ? "(null)" : string.Join(", ", agencia),
            clavesFiltros);
    }

    /// <summary>
    /// Construye el diccionario de filtros dinámicos solo para zonificación (ID_JSON).
    /// Igual que en CuotasCobradas y Siniestros: zona, sucursal, agencia se fusionan con FiltrosDinamicos del request.
    /// Los filtros de grupo de producto, producto y plan se aplican por columna, no vía este diccionario.
    /// </summary>
    private static Dictionary<string, JsonElement>? BuildFiltrosDinamicos(
        List<string>? zona,
        List<string>? sucursal,
        List<string>? agencia,
        Dictionary<string, JsonElement>? filtrosExistentes)
    {
        var dict = filtrosExistentes != null
            ? new Dictionary<string, JsonElement>(filtrosExistentes)
            : new Dictionary<string, JsonElement>();

        if (zona != null && zona.Count > 0)
            dict["zona"] = JsonSerializer.SerializeToElement(zona);
        if (sucursal != null && sucursal.Count > 0)
            dict["sucursal"] = JsonSerializer.SerializeToElement(sucursal);
        if (agencia != null && agencia.Count > 0)
            dict["agencia"] = JsonSerializer.SerializeToElement(agencia);

        return dict.Count > 0 ? dict : null;
    }

    /// <summary>
    /// Filtros sobre sl_rp_liquidacion_detalle_pago_producto (CMP_FECHA_PAGADA, ID_SPONSOR, ID_JSON, GRUPO_PRODUCTO, PRODUCTO, PLAN/ID_PLAN).
    /// Igual que en CuotasCobradas y Siniestros: grupo/producto/plan por columna; zonificación vía FiltrosDinamicos sobre ID_JSON.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> ConstruirQueryLiquidacion(
        ReportesDbContext context,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        List<string>? sponsors,
        List<string>? gruposProducto,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        var query = context.LiquidacionDetallePagoProducto.AsNoTracking().AsQueryable();

        query = query.Where(p => p.CmpFechaPagada != null && p.CmpFechaPagada.Value < fechaHastaExclusiva);

        if (fechaDesde.HasValue)
        {
            query = query.Where(p =>
                p.CmpFechaPagada != null && p.CmpFechaPagada.Value >= fechaDesde.Value);
        }

        query = AplicarFiltroSponsorsLiquidacion(query, sponsors);
        query = AplicarFiltrosProductoGrupoYPlan(query, gruposProducto, filtrosDinamicos);

        // LIKE sobre ID_JSON (zonificación: zona, sucursal, agencia).
        query = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, p => p.IdJson!, null, preferirLike: true);

        return query;
    }

    /// <summary>
    /// Aplica filtros por columnas GRUPO_PRODUCTO, PRODUCTO y PLAN/ID_PLAN.
    /// GruposProducto viene del request (igual que en CuotasCobradas/Siniestros); producto y plan se extraen de FiltrosDinamicos si el front los envía ahí.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarFiltrosProductoGrupoYPlan(
        IQueryable<LiquidacionDetallePagoProducto> query,
        List<string>? gruposProducto,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (gruposProducto != null && gruposProducto.Count > 0)
        {
            var setGrupo = gruposProducto.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (setGrupo.Count > 0)
                query = query.Where(p => p.GrupoProducto != null && setGrupo.Contains(p.GrupoProducto.Trim()));
        }

        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        var listaProducto = ExtraerListaDesdeFiltro(filtrosDinamicos, "producto", "productos");
        if (listaProducto != null && listaProducto.Count > 0)
        {
            var setProducto = listaProducto.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (setProducto.Count > 0)
                query = query.Where(p => p.Producto != null && setProducto.Contains(p.Producto.Trim()));
        }

        var listaPlan = ExtraerListaDesdeFiltro(filtrosDinamicos, "plan", "planes");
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

        return query;
    }

    /// <summary>
    /// Extrae una lista de cadenas desde el diccionario de filtros, probando las claves indicadas (orden de prioridad).
    /// </summary>
    private static List<string>? ExtraerListaDesdeFiltro(
        Dictionary<string, JsonElement> filtrosDinamicos,
        params string[] claves)
    {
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
