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
    /// <summary>Grado de paralelismo por defecto para ventanas de fecha en exportación de Detalle Pagos y para grupales.</summary>
    private const int GradoParalelismoPredeterminadoExportacionDetallePagos = 8;

    /// <summary>Tamaño de página por defecto para exportación de filas en Detalle Pagos Grupales (OFFSET/FETCH por ventana).</summary>
    private const int TamanoPaginaPredeterminadoExportacionDetallePagos = 2000;

    private const int GradoParalelismoMinimoExportacion = 1;
    private const int GradoParalelismoMaximoExportacionPermitido = 32;
    private const int TamanoPaginaExportacionMinimo = 500;
    private const int TamanoPaginaExportacionMaximo = 10000;

    /// <summary>Cantidad de meses por lote de fechas en la exportación de Detalle de Pagos (solo reporte / <c>CMP_FECHA_PAGADA</c>).</summary>
    private const int MesesPorLoteExportacionDetallePagos = 3;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Máximo de consultas concurrentes por ventana de fechas en exportación de Detalle Pagos (no grupales) y en exportación de filas grupales.
    /// No afecta <see cref="ConsultarDetallePagosAsync"/> (consulta HTTP paginada).
    /// </summary>
    private readonly int _gradoParalelismoMaximoExportacionDetallePagos;

    /// <summary>Cantidad de filas por ventana OFFSET/FETCH solo en exportación de Detalle Pagos Grupales (segunda hoja).</summary>
    private readonly int _tamanoPaginaExportacionDetallePagos;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto, el logger y opciones de exportación desde configuración.
    /// Claves opcionales: <c>Reportes:DetallePagos:GradoParalelismoMaximoExportacion</c> (1–32, predeterminado 8; ventanas de fecha en export Detalle Pagos y grupales),
    /// <c>Reportes:DetallePagos:TamanoPaginaExportacion</c> (500–10000, predeterminado 2000; solo exportación paginada de filas en Detalle Pagos Grupales).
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

            int totalRegistros;
            await using (var contextCount = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var queryCompleta = ConstruirQueryLiquidacion(contextCount, fechaDesde, fechaHastaExclusiva, criterios);
                totalRegistros = await queryCompleta.CountAsync(cancellationToken);
            }

            if (totalRegistros == 0)
                return new List<ReporteDetallePagosItemDto>();

            List<LiquidacionDetallePagoProducto> lista;

            if (!fechaDesde.HasValue)
            {
                await using var contextUnico = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
                var query = ConstruirQueryLiquidacion(contextUnico, null, fechaHastaExclusiva, criterios);
                lista = await query
                    .OrderByDescending(p => p.CmpFechaPagada)
                    .ToListAsync(cancellationToken);
            }
            else
            {
                var ventanas = EnumerarVentanasFechasExportacionDetallePagos(
                    fechaDesde.Value,
                    fechaHastaExclusiva);
                var resultadosPorVentana = new List<LiquidacionDetallePagoProducto>[ventanas.Count];
                var opcionesParalelas = new ParallelOptions
                {
                    MaxDegreeOfParallelism = _gradoParalelismoMaximoExportacionDetallePagos,
                    CancellationToken = cancellationToken
                };

                await Parallel.ForEachAsync(
                    Enumerable.Range(0, ventanas.Count),
                    opcionesParalelas,
                    async (indice, ct) =>
                    {
                        var (inicioInclusive, finExclusivo) = ventanas[indice];
                        await using var contextVentana = await _dbContextFactory.CreateDbContextAsync(ct);
                        var queryVentana = ConstruirQueryLiquidacionPorRangoCmpFechaPagada(
                            contextVentana,
                            inicioInclusive,
                            finExclusivo,
                            criterios);
                        var loteVentana = await queryVentana
                            .OrderByDescending(p => p.CmpFechaPagada)
                            .ToListAsync(ct);
                        resultadosPorVentana[indice] = loteVentana;
                    });

                lista = new List<LiquidacionDetallePagoProducto>(totalRegistros);
                for (var i = ventanas.Count - 1; i >= 0; i--)
                {
                    var lote = resultadosPorVentana[i];
                    if (lote is { Count: > 0 })
                        lista.AddRange(lote);
                }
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

            return totales;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener totales de detalle de pagos", ex);
            throw new ErrorOperacionException("Error al obtener totales de detalle de pagos", ex);
        }
    }

    /// <summary>
    /// Consulta traducible a SQL con la misma agregación que <see cref="ObtenerTotalesAgregadosDesdeQueryAsync"/>
    /// (incluye suma de retenciones con <c>ROUND(..., 2)</c> y prima tarjeta como en el SELECT de totales de negocio).
    /// </summary>
#pragma warning disable S3776 // Complejidad cognitiva alta permitida solo en este método por la naturaleza de la agregación requerida (múltiples condiciones y sumas).
    private static IQueryable<ReporteDetallePagosTotalesAgregadosDto> CrearQueryableTotalesAgregadosLiquidacion(
        IQueryable<LiquidacionDetallePagoProducto> query)
    {
        var cob = DetallePagosTotalesConstantes.EstadoPagoCobrado;
        var dev = DetallePagosTotalesConstantes.EstadoPagoDevolucion;
        var medioC = DetallePagosTotalesConstantes.MedioPagoCuenta;
        var medioT = DetallePagosTotalesConstantes.MedioPagoTarjeta;
        return query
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
                TotalImpuestosValor = g.Sum(p =>
                    p.IdEstadoDePago == cob && p.MedioDePago == medioT && p.CmpValorRetencion.HasValue
                        ? Math.Round(p.CmpValorRetencion.Value, 2)
                        : 0m),
                PrimaTotalTarjetasValor =
                    (g.Where(p => p.IdEstadoDePago == cob && p.MedioDePago == medioT).Sum(p => p.CmpMonto) ?? 0m)
                    - g.Sum(p =>
                        p.IdEstadoDePago == cob && p.MedioDePago == medioT && p.CmpValorRetencion.HasValue
                            ? Math.Round(p.CmpValorRetencion.Value, 2)
                            : 0m),
                TotalDevolucionesCantidad = g.Count(p => p.IdEstadoDePago == dev && p.IdPagoCuota != null),
                TotalDevolucionesValor = -Math.Abs(g.Where(p => p.IdEstadoDePago == dev).Sum(p => p.CmpMonto) ?? 0m)
            });
    }
#pragma warning restore CS0436

    /// <summary>
    /// Ejecuta la agregación LINQ (GroupBy + Select) equivalente al SQL de totales (TOT_PER_*, TOT_CTAS_*, TOT_TARJ_*, TOT_DEV_*).
    /// </summary>
    private static async Task<ReporteDetallePagosTotalesAgregadosDto?> ObtenerTotalesAgregadosDesdeQueryAsync(
        IQueryable<LiquidacionDetallePagoProducto> query,
        CancellationToken cancellationToken) =>
        await CrearQueryableTotalesAgregadosLiquidacion(query).SingleOrDefaultAsync(cancellationToken);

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
        query = AplicarRangoCmpFechaPagadaLiquidacion(query, fechaDesde, fechaHastaExclusiva);
        return AplicarCriteriosLiquidacionDetallePagosSinRangoFechas(query, c);
    }

    /// <summary>
    /// Misma consulta que <see cref="ConstruirQueryLiquidacion"/> pero acotando <c>CMP_FECHA_PAGADA</c> a
    /// <c>[inicioInclusive, finExclusivo)</c> (medio abierto, alineado al límite exclusivo del reporte).
    /// Usado solo en exportación por lotes de fechas.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> ConstruirQueryLiquidacionPorRangoCmpFechaPagada(
        ReportesDbContext context,
        DateTime inicioInclusive,
        DateTime finExclusivo,
        CriteriosQueryLiquidacionDetallePagos c)
    {
        var query = context.LiquidacionDetallePagoProducto.AsNoTracking().AsQueryable();
        query = AplicarRangoCmpFechaPagadaLiquidacion(query, inicioInclusive, finExclusivo);
        return AplicarCriteriosLiquidacionDetallePagosSinRangoFechas(query, c);
    }

    /// <summary>
    /// Restringe por <c>CMP_FECHA_PAGADA</c>: no nula, mayor o igual a <paramref name="fechaDesdeInclusive"/> si aplica, y estrictamente menor que <paramref name="fechaHastaExclusiva"/>.
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarRangoCmpFechaPagadaLiquidacion(
        IQueryable<LiquidacionDetallePagoProducto> query,
        DateTime? fechaDesdeInclusive,
        DateTime fechaHastaExclusiva)
    {
        query = query.Where(p => p.CmpFechaPagada != null && p.CmpFechaPagada.Value < fechaHastaExclusiva);
        if (fechaDesdeInclusive.HasValue)
        {
            query = query.Where(p =>
                p.CmpFechaPagada != null && p.CmpFechaPagada.Value >= fechaDesdeInclusive.Value);
        }

        return query;
    }

    /// <summary>
    /// Sponsors, producto/plan y filtros dinámicos de zonificación (sin rango de <c>CMP_FECHA_PAGADA</c>).
    /// </summary>
    private static IQueryable<LiquidacionDetallePagoProducto> AplicarCriteriosLiquidacionDetallePagosSinRangoFechas(
        IQueryable<LiquidacionDetallePagoProducto> query,
        CriteriosQueryLiquidacionDetallePagos c)
    {
        if (!EstaEnSeleccionadoTodos(c.SeleccionadoTodos, "sponsor", "sponsors"))
            query = AplicarFiltroSponsorsLiquidacion(query, c.Sponsors);
        var gruposProductoEfectivos = c.GruposProducto ?? ExtraerListaDesdeFiltro(c.FiltrosCompletosRequest, DetallePagosFiltroClavesConstantes.GrupoProducto, DetallePagosFiltroClavesConstantes.GruposProducto, DetallePagosFiltroClavesConstantes.GrupoProductos);
        query = AplicarFiltrosProductoGrupoYPlan(query, gruposProductoEfectivos, c.Productos, c.Planes, c.FiltrosCompletosRequest, c.SeleccionadoTodos);

        query = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, c.FiltrosZonificacion, p => p.IdJson!, null, preferirLike: true);

        return query;
    }

    /// <summary>
    /// Parte el intervalo <c>[inicioInclusive, finExclusivo)</c> en tramos consecutivos de hasta <see cref="MesesPorLoteExportacionDetallePagos"/> meses
    /// (el último tramo puede ser más corto). No solapa tramos; el fin de uno es el inicio del siguiente.
    /// </summary>
    private static List<(DateTime InicioInclusive, DateTime FinExclusivo)> EnumerarVentanasFechasExportacionDetallePagos(
        DateTime inicioInclusive,
        DateTime finExclusivo)
    {
        var lista = new List<(DateTime, DateTime)>();
        if (inicioInclusive >= finExclusivo)
            return lista;

        var ws = inicioInclusive;
        while (ws < finExclusivo)
        {
            var candidatoFin = ws.AddMonths(MesesPorLoteExportacionDetallePagos);
            var we = candidatoFin < finExclusivo ? candidatoFin : finExclusivo;
            lista.Add((ws, we));
            ws = we;
        }

        return lista;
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

    private static short? MapearIdEstadoDePagoACorto(int? idEstadoDePago)
    {
        if (idEstadoDePago == null)
            return null;
        var v = idEstadoDePago.Value;
        return v >= short.MinValue && v <= short.MaxValue ? (short)v : null;
    }
}
