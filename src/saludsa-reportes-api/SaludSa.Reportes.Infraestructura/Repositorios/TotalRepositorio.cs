using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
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
/// Implementación del repositorio de totales usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class TotalRepositorio : ITotalRepositorio
{
    private const int TamanoPaginaExportacionTotales = 2000;
    private const int GradoParalelismoMaximoExportacionTotales = 4;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Tipo interno que representa el resultado del join de hechos con métricas.
    /// Esquema SPR_ASB_CONSULTA_SEGUROS_CONSOLIDADO: solo HECHOS + PAGOS + SERV + DEV.
    /// </summary>
    internal sealed class JoinResult
    {
        public HechoContratoProyectado hechos { get; set; } = null!;
        public MetricaPago? pag { get; set; }
        public MetricaServicio? serv { get; set; }
        public MetricaDevolucion? dev { get; set; }
    }

    /// <summary>
    /// Proyección de HechoContrato con columnas desnormalizadas (SPR_ASB_CONSULTA_SEGUROS_CONSOLIDADO).
    /// </summary>
    internal sealed class HechoContratoProyectado
    {
        public int? IdClientePlanProducto { get; set; }
        public int? IdCliente { get; set; }
        public short? IdVendedor { get; set; }
        public int? IdProducto { get; set; }
        public int? IdPlan { get; set; }
        public short? IdSponsor { get; set; }
        public string? NumeroCertificado { get; set; }
        public DateTime? CmpFechaVenta { get; set; }
        public DateTime? FechaCoberturaDesde { get; set; }
        public DateTime? FechaCoberturaHasta { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? Estado { get; set; }
        public string? MotivoCancelacion { get; set; }
        public string? TipoVenta { get; set; }
        public DateTime? FechaDigitalizacion { get; set; }
        public string? IdJson { get; set; }
        public string? FormaPago { get; set; }
        public string? DescripcionJson { get; set; }
        public short? IdSucursal { get; set; }
        public string? Sucursal { get; set; }
        public string? Sponsor { get; set; }
        public string? TipoIdentificacion { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public short? NacionalidadTitular { get; set; }
        /// <summary>Nombre del país desde sl_rp_dim_clientes (PAIS). Prioridad sobre código NacionalidadTitular.</summary>
        public string? NacionalidadNombre { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public string? CargoVendedor { get; set; }
        public string? IdentificacionContratante { get; set; }
        public string? NombreContratante { get; set; }
        public string? Producto { get; set; }
        public string? Plan { get; set; }
        public DateTime? FechaActivacionPlan { get; set; }
        public short? IdGrupoProducto { get; set; }
        public string? GrupoProducto { get; set; }
        /// <summary>Desde sl_rp_hechos_contratos_pagos (solo flujo FechaCobro).</summary>
        public string? TipoCuenta { get; set; }
        /// <summary>Desde sl_rp_hechos_contratos_pagos; orden por este campo en FechaCobro.</summary>
        public DateTime? FechaPagada { get; set; }
    }

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public TotalRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Consulta el reporte total con los filtros especificados y paginación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, tipo fecha, zonificación, etc.)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros que coinciden con los filtros</returns>
    public async Task<(List<ReporteTotalItemDto> Datos, int TotalRegistros)> ConsultarTotalesAsync(
        ReporteTotalConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var propsInicio = ObtenerPropsRequestConsulta(request, pagina, tamanoPagina);
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var (fechaDesde, fechaHastaExclusiva) = ConvertirFechas(request.FechaDesde, request.FechaHasta);

            if (request.TipoFecha == TipoFecha.FechaCobro)
            {
                var queryFechaCobro = ConstruirQueryFechaCobroConJoins(context);
                queryFechaCobro = AplicarFiltroFechaCobro(queryFechaCobro, fechaDesde, fechaHastaExclusiva);
                queryFechaCobro = AplicarTodosLosFiltros(queryFechaCobro, request);

                var totalCobro = await queryFechaCobro
                    .Select(x => x.hechos.IdClientePlanProducto)
                    .Distinct()
                    .CountAsync(cancellationToken);

                var idsPaginadosCobro = await queryFechaCobro
                    .OrderByDescending(x => x.hechos.FechaPagada ?? DateTime.MinValue)
                    .Select(x => x.hechos.IdClientePlanProducto)
                    .Distinct()
                    .Skip((pagina - 1) * tamanoPagina)
                    .Take(tamanoPagina)
                    .ToListAsync(cancellationToken);

                if (idsPaginadosCobro.Count == 0)
                    return (new List<ReporteTotalItemDto>(), totalCobro);

                var queryPorIdsCobro = queryFechaCobro
                    .Where(x => x.hechos.IdClientePlanProducto != null && idsPaginadosCobro.Contains(x.hechos.IdClientePlanProducto.Value))
                    .OrderByDescending(x => x.hechos.FechaPagada ?? DateTime.MinValue);

                var datosBrutosCobro = await ProyectarYMaterializarDatosAsync(queryPorIdsCobro, cancellationToken);
                var datosCobro = DeduplicarPorIdClientePlanProducto(datosBrutosCobro ?? new List<ReporteTotalItemDto>());
                return (datosCobro, totalCobro);
            }

            var queryHechosParaContar = context.HechosContratos.AsNoTracking();
            queryHechosParaContar = AplicarFiltroFechaHechos(queryHechosParaContar, request.TipoFecha, fechaDesde, fechaHastaExclusiva, context);
            queryHechosParaContar = AplicarTodosLosFiltrosHechos(queryHechosParaContar, request);
            var totalRegistros = await ContarRegistrosHechos(queryHechosParaContar, cancellationToken);

            var idsPaginados = await queryHechosParaContar
                .OrderByDescending(h => h.FechaCoberturaDesde ?? DateTime.MinValue)
                .Select(h => h.IdClientePlanProducto)
                .Distinct()
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            if (idsPaginados.Count == 0)
                return (new List<ReporteTotalItemDto>(), totalRegistros);

            var queryBase = ConstruirQueryBaseConJoins(context);
            queryBase = AplicarFiltroFecha(queryBase, request.TipoFecha, fechaDesde, fechaHastaExclusiva);
            queryBase = AplicarTodosLosFiltros(queryBase, request);
            var queryPorIds = queryBase
                .Where(x => x.hechos.IdClientePlanProducto != null && idsPaginados.Contains(x.hechos.IdClientePlanProducto.Value))
                .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);
            var datosBrutos = await ProyectarYMaterializarDatosAsync(queryPorIds, cancellationToken);
            var datos = DeduplicarPorIdClientePlanProducto(datosBrutos ?? new List<ReporteTotalItemDto>());

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            var propsError = new Dictionary<string, string>(propsInicio ?? new Dictionary<string, string>()) { ["Mensaje"] = ex.Message };
            _loggerEventGrid.Error("Error al consultar totales - Reporte Total", ex, propsError);
            throw new InvalidOperationException("Error al consultar totales. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Devuelve <b>todas</b> las filas del Reporte Total que cumplen los filtros del <paramref name="request"/>, para exportación (p. ej. Excel).
    /// No hay paginación en la API: el resultado es una lista completa en memoria.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Fechas.</b> Misma regla que <see cref="ConsultarTotalesAsync"/>: <see cref="ConvertirFechas"/> y límite superior
    /// <c>&lt; fechaHastaExclusiva</c> (el día indicado en <c>FechaHasta</c> queda incluido como día calendario).
    /// </para>
    /// <para>
    /// <b>Rendimiento.</b> El detalle puede leerse de Fabric en <b>lotes</b> de IDs (consultas en paralelo). Eso no recorta el conjunto:
    /// solo fragmenta el trabajo contra la base; la lista devuelta sigue siendo el universo filtrado.
    /// </para>
    /// <para><b>Cuando <see cref="TipoFecha"/> es <see cref="TipoFecha.FechaCobro"/></b></para>
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// Tabla base <c>sl_rp_hechos_contratos_pagos</c> y <c>LEFT JOIN</c> a <c>sl_rp_metricas_pagos</c>,
    /// <c>sl_rp_metricas_servicio</c> y <c>sl_rp_metricas_devolucion</c> — ver <see cref="ConstruirQueryFechaCobroConJoins"/>.
    /// No se une <c>sl_rp_dim_clientes</c>.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// Filtro temporal sobre <c>FECHA_PAGADA</c>: <see cref="AplicarFiltroFechaCobro"/>.
    /// Si hay <c>FechaDesde</c>: <c>&gt;= fechaDesde</c> y <c>&lt; fechaHastaExclusiva</c>. Si no hay desde: solo <c>&lt; fechaHastaExclusiva</c>.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// Nacionalidad en el DTO proviene únicamente de columnas desnormalizadas en pagos (p. ej. <c>NACIONALIDAD_TITULAR</c>), no del nombre de país en dimensión de clientes.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// Tras los <c>LEFT JOIN</c> puede haber más de una fila por <c>ID_CLIENTE_PLAN_PRODUCTO</c>. Se deduplica con
    /// <see cref="DeduplicarPorIdClientePlanProducto"/> (una fila por ID, priorizando el orden ya aplicado por <c>FECHA_PAGADA</c> descendente).
    /// </description>
    /// </item>
    /// </list>
    /// <para>
    /// <b>Cualquier otro <see cref="TipoFecha"/></b> usa <c>sl_rp_hechos_contratos</c>, incluye join a dimensión de clientes en el armado del detalle
    /// y puede devolver varias filas con el mismo <c>IdClientePlanProducto</c> (una por registro de hecho), según la lógica del reporte.
    /// </para>
    /// </remarks>
    /// <param name="request">Filtros de exportación (fechas, tipo de fecha, productos, sponsors, JSON dinámico, etc.).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista completa de ítems listos para serializar a Excel u otro formato de exportación.</returns>
    public async Task<List<ReporteTotalItemDto>> ConsultarTotalesParaExportarAsync(
        ReporteTotalExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var propsInicio = ObtenerPropsRequestExportar(request);
        try
        {
            var (fechaDesde, fechaHastaExclusiva) = ConvertirFechas(request.FechaDesde, request.FechaHasta);

            if (request.TipoFecha == TipoFecha.FechaCobro)
            {
                List<int> idsCobroOrdenados;
                await using (var contextIds = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
                {
                    idsCobroOrdenados = await ObtenerIdsOrdenadosFechaCobroAsync(
                        contextIds, request, fechaDesde, fechaHastaExclusiva, cancellationToken);
                }
                if (idsCobroOrdenados.Count == 0)
                    return new List<ReporteTotalItemDto>();

                var datosBrutosCobro = await ExportarTotalesFechaCobroPorLotesEnParaleloAsync(
                    idsCobroOrdenados, cancellationToken);
                // DISTINCT por ID_CLIENTE_PLAN_PRODUCTO: los LEFT JOIN a métricas pueden multiplicar filas antes de materializar.
                return DeduplicarPorIdClientePlanProducto(datosBrutosCobro);
            }

            List<int> todosLosIds;
            bool hayRegistrosSinId;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var queryHechosParaExportar = contextExport.HechosContratos.AsNoTracking();
                queryHechosParaExportar = AplicarFiltroFechaHechos(
                    queryHechosParaExportar, request.TipoFecha, fechaDesde, fechaHastaExclusiva, contextExport);
                queryHechosParaExportar = AplicarTodosLosFiltrosHechos(queryHechosParaExportar, request);

                var totalHechos = await ContarRegistrosHechos(queryHechosParaExportar, cancellationToken);
                if (totalHechos == 0)
                    return new List<ReporteTotalItemDto>();

                // Sin Distinct: preserva las 7369 ocurrencias reales (incluye duplicados de IdClientePlanProducto)
                todosLosIds = await queryHechosParaExportar
                    .Where(h => h.IdClientePlanProducto != null)
                    .OrderByDescending(h => h.FechaCoberturaDesde ?? DateTime.MinValue)
                    .Select(h => h.IdClientePlanProducto!.Value)
                    .ToListAsync(cancellationToken);

                hayRegistrosSinId = await queryHechosParaExportar
                    .AnyAsync(h => h.IdClientePlanProducto == null, cancellationToken);
            }

            if (todosLosIds.Count == 0 && !hayRegistrosSinId)
                return new List<ReporteTotalItemDto>();

            // IDs únicos para el batch fetch eficiente
            var idsUnicos = todosLosIds.Distinct().ToList();

            var datosBrutos = idsUnicos.Count > 0
                ? await ExportarTotalesFechaVentaPorLotesEnParaleloAsync(
                    request, fechaDesde, fechaHastaExclusiva, idsUnicos, cancellationToken)
                : new List<ReporteTotalItemDto>();

            // 1 fila por ID único → diccionario para lookup O(1)
            var datosPorId = DeduplicarPorIdClientePlanProducto(datosBrutos)
                .Where(d => d.IdClientePlanProducto.HasValue)
                .ToDictionary(d => d.IdClientePlanProducto!.Value);

            // Expandir al total real: cada entrada en todosLosIds (con duplicados) mapea a su fila
            var datos = todosLosIds
                .Where(id => datosPorId.ContainsKey(id))
                .Select(id => datosPorId[id])
                .ToList();

            if (hayRegistrosSinId)
            {
                var registrosSinId = await ExportarRegistrosSinIdFechaVentaAsync(
                    request, fechaDesde, fechaHastaExclusiva, cancellationToken);
                datos.AddRange(registrosSinId);
            }

            return datos;
        }
        catch (Exception ex)
        {
            var propsError = new Dictionary<string, string>(propsInicio ?? new Dictionary<string, string>()) { ["Mensaje"] = ex.Message };
            _loggerEventGrid.Error("Error al consultar totales para exportar - Reporte Total", ex, propsError);
            throw new InvalidOperationException("Error al consultar totales para exportar. Ver excepción interna para más detalles.", ex);
        }
    }


    /// <summary>
    /// Obtiene propiedades del request de consulta para logging.
    /// </summary>
    private static Dictionary<string, string>? ObtenerPropsRequestConsulta(
        ReporteTotalConsultaRequest request,
        int pagina,
        int tamanoPagina)
    {
        var props = CrearPropsRequestBase(request.FechaDesde, request.FechaHasta, request.TipoFecha,
            request.Productos, request.Planes, request.Sponsors, request.Vendedores);
        props["Pagina"] = pagina.ToString();
        props["TamanoPagina"] = tamanoPagina.ToString();
        return props;
    }

    /// <summary>
    /// Obtiene propiedades del request de exportación para logging.
    /// </summary>
    private static Dictionary<string, string>? ObtenerPropsRequestExportar(ReporteTotalExportarRequest request) =>
        CrearPropsRequestBase(request.FechaDesde, request.FechaHasta, request.TipoFecha,
            request.Productos, request.Planes, request.Sponsors, request.Vendedores);

    /// <summary>
    /// Crea diccionario base de propiedades para logging. Elimina duplicación entre consulta y exportar.
    /// </summary>
    private static Dictionary<string, string> CrearPropsRequestBase(
        string? fechaDesde,
        string? fechaHasta,
        TipoFecha tipoFecha,
        List<string>? productos,
        List<string>? planes,
        List<string>? sponsors,
        List<string>? vendedores) =>
        new()
        {
            { "FechaDesde", fechaDesde ?? "null" },
            { "FechaHasta", fechaHasta ?? "null" },
            { "TipoFecha", tipoFecha.ToString() },
            { "Productos", productos != null ? string.Join(",", productos) : "null" },
            { "Planes", planes != null ? string.Join(",", planes) : "null" },
            { "Sponsors", sponsors != null ? string.Join(",", sponsors) : "null" },
            { "Vendedores", vendedores != null ? string.Join(",", vendedores) : "null" }
        };

    /// <summary>
    /// Parsea una lista de strings a una lista de enteros, filtrando valores inválidos
    /// </summary>
    /// <param name="valores">Lista de strings a parsear</param>
    /// <returns>Lista de enteros parseados</returns>
    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();

        return valores
            .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
            .Select(p => int.Parse(p))
            .ToList();
    }

    /// <summary>
    /// Parsea una lista de strings a una lista de short, filtrando valores inválidos
    /// </summary>
    /// <param name="valores">Lista de strings a parsear</param>
    /// <returns>Lista de short parseados</returns>
    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();

        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(v => short.Parse(v))
            .ToList();
    }

    /// <summary>
    /// Construye la consulta base con JOINs para flujo FechaVenta (CMP_FECHA_VENTA):
    /// FROM sl_rp_hechos_contratos HECHOS
    /// LEFT JOIN sl_rp_metricas_pagos PAGOS ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = PAGOS.ID_CLIENTE_PLAN_PRODUCTO
    /// LEFT JOIN sl_rp_metricas_servicio SERV ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = SERV.ID_CLIENTE_PLAN_PRODUCTO
    /// LEFT JOIN sl_rp_metricas_devolucion DEV ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = DEV.ID_CLIENTE_PLAN_PRODUCTO
    /// Proyección: HECHOS (identificación, comercial, plan, zonificación) + PAGOS (CUOTAS_COBRADAS, CUOTAS_DEVUELTAS, fechas) + SERV (NUM_CITAS, NUM_QUEJAS) + DEV (VALORES_DEVUELTOS, ULTIMA_FECHA_DEVOLUCION).
    /// </summary>
    private static IQueryable<JoinResult> ConstruirQueryBaseConJoins(ReportesDbContext context)
    {
        return from hechos in context.HechosContratos.AsNoTracking()
               join dim in context.DimClientes.AsNoTracking()
                   on hechos.IdCliente equals dim.IdCliente into dimGroup
               from dim in dimGroup.DefaultIfEmpty()
               join pagos in context.MetricasPagos
                   on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto into pagosGroup
               from pag in pagosGroup.DefaultIfEmpty()
               join servicio in context.MetricasServicio
                   on hechos.IdClientePlanProducto equals servicio.IdClientePlanProducto into servicioGroup
               from serv in servicioGroup.DefaultIfEmpty()
               join devolucion in context.MetricasDevolucion
                   on hechos.IdClientePlanProducto equals devolucion.IdClientePlanProducto into devolucionGroup
               from dev in devolucionGroup.DefaultIfEmpty()
               select new JoinResult
               {
                   hechos = new HechoContratoProyectado
                   {
                       IdClientePlanProducto = hechos.IdClientePlanProducto,
                       IdCliente = hechos.IdCliente,
                       IdVendedor = hechos.IdVendedor,
                       IdProducto = hechos.IdProducto,
                       IdPlan = hechos.IdPlan,
                       IdSponsor = hechos.IdSponsor,
                       NumeroCertificado = hechos.NumeroCertificado,
                       CmpFechaVenta = hechos.CmpFechaVenta,
                       FechaCoberturaDesde = hechos.FechaCoberturaDesde,
                       FechaCoberturaHasta = hechos.FechaCoberturaHasta,
                       FechaCancelacion = hechos.FechaCancelacion,
                       Estado = hechos.Estado,
                       MotivoCancelacion = hechos.MotivoCancelacion,
                       TipoVenta = hechos.TipoVenta,
                       FechaDigitalizacion = hechos.FechaDigitalizacion,
                       IdJson = hechos.IdJson,
                       FormaPago = hechos.FormaPago,
                       DescripcionJson = hechos.DescripcionJson,
                       IdSucursal = hechos.IdSucursal,
                       Sucursal = hechos.Sucursal,
                       Sponsor = hechos.Sponsor,
                       TipoIdentificacion = hechos.TipoIdentificacion,
                       IdentificacionTitular = hechos.IdentificacionTitular,
                       NombreTitular = hechos.NombreTitular,
                       NacionalidadTitular = hechos.NacionalidadTitular,
                       NacionalidadNombre = dim != null ? dim.Nacionalidad : null,
                       IdentificacionVendedor = hechos.IdentificacionVendedor,
                       NombreVendedor = hechos.NombreVendedor,
                       CargoVendedor = hechos.CargoVendedor,
                       IdentificacionContratante = hechos.IdentificacionContratante,
                       NombreContratante = hechos.NombreContratante,
                       Producto = hechos.Producto,
                       Plan = hechos.Plan,
                       FechaActivacionPlan = hechos.FechaActivacionPlan,
                       IdGrupoProducto = hechos.IdGrupoProducto,
                       GrupoProducto = hechos.GrupoProducto,
                       TipoCuenta = hechos.TipoCuenta,
                       FechaPagada = (DateTime?)null
                   },
                   pag = pag,
                   serv = serv,
                   dev = dev
               };
    }

    /// <summary>
    /// Construye la consulta para tipo FechaCobro (FECHA_PAGADA), alineada al SQL de referencia (sin dim de clientes):
    /// FROM sl_rp_hechos_contratos_pagos HECHOS
    /// LEFT JOIN sl_rp_metricas_pagos PAGOS ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = PAGOS.ID_CLIENTE_PLAN_PRODUCTO
    /// LEFT JOIN sl_rp_metricas_servicio SERV ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = SERV.ID_CLIENTE_PLAN_PRODUCTO
    /// LEFT JOIN sl_rp_metricas_devolucion DEV ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = DEV.ID_CLIENTE_PLAN_PRODUCTO
    /// WHERE FECHA_PAGADA >= fechaDesde AND FECHA_PAGADA &lt; fechaHastaExclusiva.
    /// Proyección: HECHOS (identificación, comercial, plan, zonificación) + PAGOS + SERV + DEV.
    /// Nacionalidad en DTO: solo desde columnas de HECHOS (<c>NacionalidadNombre</c> queda nulo; ver proyección a DTO).
    /// </summary>
    private static IQueryable<JoinResult> ConstruirQueryFechaCobroConJoins(ReportesDbContext context)
    {
        return from hechos in context.HechosContratosPagos.AsNoTracking()
               join pagos in context.MetricasPagos
                   on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto into pagosGroup
               from pag in pagosGroup.DefaultIfEmpty()
               join servicio in context.MetricasServicio
                   on hechos.IdClientePlanProducto equals servicio.IdClientePlanProducto into servicioGroup
               from serv in servicioGroup.DefaultIfEmpty()
               join devolucion in context.MetricasDevolucion
                   on hechos.IdClientePlanProducto equals devolucion.IdClientePlanProducto into devolucionGroup
               from dev in devolucionGroup.DefaultIfEmpty()
               select new JoinResult
               {
                   hechos = new HechoContratoProyectado
                   {
                       IdClientePlanProducto = hechos.IdClientePlanProducto,
                       IdCliente = hechos.IdCliente,
                       IdVendedor = hechos.IdVendedor,
                       IdProducto = hechos.IdProducto,
                       IdPlan = hechos.IdPlan,
                       IdSponsor = hechos.IdSponsor,
                       NumeroCertificado = hechos.NumeroCertificado,
                       CmpFechaVenta = hechos.CmpFechaVenta,
                       FechaCoberturaDesde = hechos.FechaCoberturaDesde,
                       FechaCoberturaHasta = hechos.FechaCoberturaHasta,
                       FechaCancelacion = hechos.FechaCancelacion,
                       Estado = hechos.Estado,
                       MotivoCancelacion = hechos.MotivoCancelacion,
                       TipoVenta = hechos.TipoVenta,
                       FechaDigitalizacion = hechos.FechaDigitalizacion,
                       IdJson = hechos.IdJson,
                       FormaPago = hechos.FormaPago,
                       DescripcionJson = hechos.DescripcionJson,
                       IdSucursal = hechos.IdSucursal,
                       Sucursal = hechos.Sucursal,
                       Sponsor = hechos.Sponsor,
                       TipoIdentificacion = hechos.TipoIdentificacion,
                       IdentificacionTitular = hechos.IdentificacionTitular,
                       NombreTitular = hechos.NombreTitular,
                       NacionalidadTitular = hechos.NacionalidadTitular,
                       NacionalidadNombre = null,
                       IdentificacionVendedor = hechos.IdentificacionVendedor,
                       NombreVendedor = hechos.NombreVendedor,
                       CargoVendedor = hechos.CargoVendedor,
                       IdentificacionContratante = hechos.IdentificacionContratante,
                       NombreContratante = hechos.NombreContratante,
                       Producto = hechos.Producto,
                       Plan = hechos.Plan,
                       FechaActivacionPlan = hechos.FechaActivacionPlan,
                       IdGrupoProducto = hechos.IdGrupoProducto,
                       GrupoProducto = hechos.GrupoProducto,
                       TipoCuenta = hechos.TipoCuenta,
                       FechaPagada = hechos.FechaPagada
                   },
                   pag = pag,
                   serv = serv,
                   dev = dev
               };
    }

    /// <summary>
    /// Aplica filtro por FECHA_PAGADA (rango fechaDesde–fechaHastaExclusiva) para flujo FechaCobro.
    /// </summary>
    private static IQueryable<JoinResult> AplicarFiltroFechaCobro(
        IQueryable<JoinResult> queryBase,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva)
    {
        if (fechaDesde.HasValue)
        {
            return queryBase.Where(x => x.hechos.FechaPagada != null &&
                x.hechos.FechaPagada.Value >= fechaDesde.Value &&
                x.hechos.FechaPagada.Value < fechaHastaExclusiva);
        }
        return queryBase.Where(x => x.hechos.FechaPagada != null &&
            x.hechos.FechaPagada.Value < fechaHastaExclusiva);
    }

    /// <summary>
    /// Convierte las fechas desde string a DateTime y calcula la fecha hasta exclusiva
    /// </summary>
    /// <param name="fechaDesdeStr">Fecha desde en formato string (puede ser null)</param>
    /// <param name="fechaHastaStr">Fecha hasta en formato string</param>
    /// <returns>Tupla con fecha desde (nullable) y fecha hasta exclusiva</returns>
    /// <exception cref="ArgumentException">Cuando alguna fecha no puede ser convertida</exception>
    private static (DateTime? fechaDesde, DateTime fechaHastaExclusiva) ConvertirFechas(string? fechaDesdeStr, string fechaHastaStr)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(fechaDesdeStr))
        {
            var fechaDesdeTemp = Formato.StringToDateTime(fechaDesdeStr)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            // Si solo viene fecha (dd/MM/yyyy), usar inicio del día (00:00:00) para incluir el día en el rango.
            // Igual que en Reporte Ventas (VentaRepositorio).
            fechaDesde = fechaDesdeStr.Trim().Length == 10 ? fechaDesdeTemp.Date : fechaDesdeTemp;
        }

        var fechaHastaTemp = Formato.StringToDateTime(fechaHastaStr)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        // Si solo viene fecha (dd/MM/yyyy), usar inicio del día para que CalcularFechaHastaExclusiva incluya el día. Aplica a FechaVenta y FechaCobro.
        var fechaHasta = fechaHastaStr.Trim().Length == 10 ? fechaHastaTemp.Date : fechaHastaTemp;
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        return (fechaDesde, fechaHastaExclusiva);
    }

    /// <summary>
    /// Aplica el filtro de fecha a la consulta base según el tipo de fecha especificado
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicará el filtro</param>
    /// <param name="tipoFecha">Tipo de fecha a filtrar (FechaVenta o FechaCobro)</param>
    /// <param name="fechaDesde">Fecha desde para el filtro (puede ser null)</param>
    /// <param name="fechaHastaExclusiva">Fecha hasta exclusiva para el filtro</param>
    /// <returns>Consulta con el filtro de fecha aplicado</returns>
    private static IQueryable<JoinResult> AplicarFiltroFecha(
        IQueryable<JoinResult> queryBase,
        TipoFecha tipoFecha,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva)
    {
        if (tipoFecha == TipoFecha.FechaVenta)
        {
            if (fechaDesde.HasValue)
            {
                // HECHOS.CMP_FECHA_VENTA >= fechaDesde AND HECHOS.CMP_FECHA_VENTA < fechaHastaExclusiva (excluir NULL)
                return queryBase.Where(x => x.hechos.CmpFechaVenta != null &&
                    x.hechos.CmpFechaVenta >= fechaDesde.Value &&
                    x.hechos.CmpFechaVenta < fechaHastaExclusiva);
            }
            else
            {
                // Solo fechaHasta: HECHOS.CMP_FECHA_VENTA < fechaHastaExclusiva (excluir NULL)
                return queryBase.Where(x => x.hechos.CmpFechaVenta != null &&
                    x.hechos.CmpFechaVenta < fechaHastaExclusiva);
            }
        }
        
        if (tipoFecha == TipoFecha.FechaCobro)
        {
            // IMPORTANTE: MetricaPago es una entidad sin clave (keyless)
            // No podemos comparar la entidad directamente con null, solo podemos verificar sus propiedades
            // EF Core traducirá esto correctamente a SQL verificando si el LEFT JOIN devolvió un valor
#pragma warning disable S2259, CS8602 // Null pointer dereference - Justificación: MetricaPago es entidad keyless y EF Core traduce correctamente la verificación de propiedades a SQL para LEFT JOINs
            if (fechaDesde.HasValue)
            {
                return queryBase.Where(x => x.pag.IdClientePlanProducto != null && 
                    x.pag.FechaRealPrimerPago != null && 
                    x.pag.FechaRealPrimerPago!.Value >= fechaDesde.Value && 
                    x.pag.FechaRealPrimerPago!.Value < fechaHastaExclusiva);
            }
            else
            {
                return queryBase.Where(x => x.pag.IdClientePlanProducto != null && 
                    x.pag.FechaRealPrimerPago != null && 
                    x.pag.FechaRealPrimerPago!.Value < fechaHastaExclusiva);
            }
#pragma warning restore S2259, CS8602
        }

        return queryBase;
    }

    /// <summary>
    /// Aplica todos los filtros de la solicitud de consulta a la consulta base
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicarán los filtros</param>
    /// <param name="request">Solicitud de consulta con los filtros a aplicar</param>
    /// <returns>Consulta con todos los filtros aplicados</returns>
    private static IQueryable<JoinResult> AplicarTodosLosFiltros(
        IQueryable<JoinResult> queryBase,
        ReporteTotalConsultaRequest request)
    {
        return AplicarTodosLosFiltrosComunes(
            queryBase,
            request.Productos,
            request.Planes,
            request.Sponsors,
            request.GrupoProducto,
            request.Vendedores,
            request.FiltrosDinamicos);
    }

    /// <summary>
    /// Aplica todos los filtros de la solicitud de exportación a la consulta base
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicarán los filtros</param>
    /// <param name="request">Solicitud de exportación con los filtros a aplicar</param>
    /// <returns>Consulta con todos los filtros aplicados</returns>
    private static IQueryable<JoinResult> AplicarTodosLosFiltros(
        IQueryable<JoinResult> queryBase,
        ReporteTotalExportarRequest request)
    {
        return AplicarTodosLosFiltrosComunes(
            queryBase,
            request.Productos,
            request.Planes,
            request.Sponsors,
            request.GrupoProducto,
            request.Vendedores,
            request.FiltrosDinamicos);
    }

    /// <summary>
    /// Aplica todos los filtros comunes compartidos entre ConsultaRequest y ExportarRequest.
    /// Elimina duplicación de código entre ambos métodos sobrecargados.
    /// </summary>
    private static IQueryable<JoinResult> AplicarTodosLosFiltrosComunes(
        IQueryable<JoinResult> queryBase,
        List<string>? productos,
        List<string>? planes,
        List<string>? sponsors,
        List<string>? grupoProducto,
        List<string>? vendedores,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        queryBase = AplicarFiltroProductos(queryBase, productos);
        queryBase = AplicarFiltroPlanes(queryBase, planes);
        queryBase = AplicarFiltroSponsors(queryBase, sponsors);
        queryBase = AplicarFiltroGruposProducto(queryBase, grupoProducto);
        queryBase = AplicarFiltroVendedores(queryBase, vendedores);
        queryBase = AplicarFiltrosDinamicos(queryBase, filtrosDinamicos);
        return queryBase;
    }

    /// <summary>
    /// Aplica el filtro de grupos de producto a la consulta base
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicará el filtro</param>
    /// <param name="gruposProducto">Lista de IDs de grupos de producto a filtrar</param>
    /// <returns>Consulta con el filtro de grupos de producto aplicado</returns>
    private static IQueryable<JoinResult> AplicarFiltroGruposProducto(IQueryable<JoinResult> queryBase, List<string>? gruposProducto)
    {
        var idsValidos = ParsearIdsShort(gruposProducto);
        if (idsValidos.Count == 0)
            return queryBase;
        return queryBase.Where(x => x.hechos.IdGrupoProducto != null && idsValidos.Contains(x.hechos.IdGrupoProducto.Value));
    }

    /// <summary>
    /// Aplica el filtro de productos a la consulta base
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicará el filtro</param>
    /// <param name="productos">Lista de IDs de productos a filtrar</param>
    /// <returns>Consulta con el filtro de productos aplicado</returns>
    private static IQueryable<JoinResult> AplicarFiltroProductos(IQueryable<JoinResult> queryBase, List<string>? productos)
    {
        var idsProductos = ParsearIdsInt(productos);
        if (idsProductos.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hechos.IdProducto != null && idsProductos.Contains(x.hechos.IdProducto.Value));
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica el filtro de planes a la consulta base.
    /// Usa ID_PLAN (SPR_ASB_CONSULTA_SEGUROS_CONSOLIDADO); si no está disponible, usa ID_PLAN_PRODUCTO.
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicará el filtro</param>
    /// <param name="planes">Lista de IDs de planes a filtrar</param>
    /// <returns>Consulta con el filtro de planes aplicado</returns>
    private static IQueryable<JoinResult> AplicarFiltroPlanes(IQueryable<JoinResult> queryBase, List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            queryBase = queryBase.Where(x =>
                x.hechos.IdPlan != null && idsPlanes.Contains(x.hechos.IdPlan.Value));
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica el filtro de sponsors a la consulta base
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicará el filtro</param>
    /// <param name="sponsors">Lista de IDs de sponsors a filtrar</param>
    /// <returns>Consulta con el filtro de sponsors aplicado</returns>
    private static IQueryable<JoinResult> AplicarFiltroSponsors(IQueryable<JoinResult> queryBase, List<string>? sponsors)
    {
        var idsSponsors = ParsearIdsShort(sponsors);
        if (idsSponsors.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hechos.IdSponsor != null && idsSponsors.Contains(x.hechos.IdSponsor.Value));
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica el filtro de vendedores a la consulta base
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicará el filtro</param>
    /// <param name="vendedores">Lista de IDs de vendedores a filtrar</param>
    /// <returns>Consulta con el filtro de vendedores aplicado</returns>
    private static IQueryable<JoinResult> AplicarFiltroVendedores(IQueryable<JoinResult> queryBase, List<string>? vendedores)
    {
        var idsVendedores = ParsearIdsShort(vendedores);
        if (idsVendedores.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hechos.IdVendedor != null && idsVendedores.Contains(x.hechos.IdVendedor.Value));
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica los filtros dinámicos basados en JSON a la consulta base
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicarán los filtros</param>
    /// <param name="filtrosDinamicos">Diccionario con los filtros dinámicos a aplicar</param>
    /// <returns>Consulta con los filtros dinámicos aplicados</returns>
    private static IQueryable<JoinResult> AplicarFiltrosDinamicos(
        IQueryable<JoinResult> queryBase,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        // En Fabric se recomienda usar preferirLike: true para evitar problemas con JSON_VALUE y TRY_CAST
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(queryBase, filtrosDinamicos, x => x.hechos.IdJson, null, preferirLike: true);
    }

    /// <summary>
    /// Aplica filtro de fecha directamente sobre HechosContratos para el conteo
    /// </summary>
    /// <param name="queryBase">Consulta base de HechosContratos</param>
    /// <param name="tipoFecha">Tipo de fecha a filtrar (FechaVenta o FechaCobro)</param>
    /// <param name="fechaDesde">Fecha desde para el filtro (puede ser null)</param>
    /// <param name="fechaHastaExclusiva">Fecha hasta exclusiva para el filtro</param>
    /// <param name="context">Contexto de base de datos para realizar JOINs si es necesario</param>
    /// <returns>Consulta con el filtro de fecha aplicado</returns>
    private static IQueryable<HechoContrato> AplicarFiltroFechaHechos(
        IQueryable<HechoContrato> queryBase,
        TipoFecha tipoFecha,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        ReportesDbContext context)
    {
        if (tipoFecha == TipoFecha.FechaVenta)
        {
            if (fechaDesde.HasValue)
            {
                // HECHOS.CMP_FECHA_VENTA >= fechaDesde AND HECHOS.CMP_FECHA_VENTA < fechaHastaExclusiva (excluir NULL)
                return queryBase.Where(x => x.CmpFechaVenta != null &&
                    x.CmpFechaVenta >= fechaDesde.Value &&
                    x.CmpFechaVenta < fechaHastaExclusiva);
            }
            else
            {
                // Solo fechaHasta: HECHOS.CMP_FECHA_VENTA < fechaHastaExclusiva (excluir NULL)
                return queryBase.Where(x => x.CmpFechaVenta != null &&
                    x.CmpFechaVenta < fechaHastaExclusiva);
            }
        }
        
        if (tipoFecha == TipoFecha.FechaCobro)
        {
            // Para FechaCobro necesitamos hacer JOIN con MetricasPagos directamente sobre HechosContratos
            // Usar un JOIN directo en lugar de Contains para evitar problemas de traducción de tipos estructurales
            if (fechaDesde.HasValue)
            {
                return from hechos in queryBase
                       join pagos in context.MetricasPagos on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto
                       where pagos.FechaRealPrimerPago != null && pagos.FechaRealPrimerPago >= fechaDesde.Value && pagos.FechaRealPrimerPago < fechaHastaExclusiva
                       select hechos;
            }
            else
            {
                return from hechos in queryBase
                       join pagos in context.MetricasPagos on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto
                       where pagos.FechaRealPrimerPago != null && pagos.FechaRealPrimerPago < fechaHastaExclusiva
                       select hechos;
            }
        }

        return queryBase;
    }

    /// <summary>
    /// Aplica todos los filtros directamente sobre HechosContratos para el conteo.
    /// </summary>
    private static IQueryable<HechoContrato> AplicarTodosLosFiltrosHechos(
        IQueryable<HechoContrato> queryBase,
        ReporteTotalConsultaRequest request) =>
        AplicarTodosLosFiltrosHechosInterno(
            queryBase,
            request.Productos,
            request.Planes,
            request.Sponsors,
            request.GrupoProducto,
            request.Vendedores,
            request.FiltrosDinamicos);

    /// <summary>
    /// Aplica todos los filtros directamente sobre HechosContratos (misma lógica que consulta, para exportar).
    /// Garantiza que consultar y exportar usen la misma población de hechos y eviten duplicados por JOINs.
    /// </summary>
    private static IQueryable<HechoContrato> AplicarTodosLosFiltrosHechos(
        IQueryable<HechoContrato> queryBase,
        ReporteTotalExportarRequest request) =>
        AplicarTodosLosFiltrosHechosInterno(
            queryBase,
            request.Productos,
            request.Planes,
            request.Sponsors,
            request.GrupoProducto,
            request.Vendedores,
            request.FiltrosDinamicos);

    /// <summary>
    /// Implementación común de filtros sobre HechosContratos. Elimina duplicación entre consulta y exportar.
    /// </summary>
    private static IQueryable<HechoContrato> AplicarTodosLosFiltrosHechosInterno(
        IQueryable<HechoContrato> queryBase,
        List<string>? productos,
        List<string>? planes,
        List<string>? sponsors,
        List<string>? grupoProducto,
        List<string>? vendedores,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        queryBase = AplicarFiltroProductosHechos(queryBase, productos);
        queryBase = AplicarFiltroPlanesHechos(queryBase, planes);
        queryBase = AplicarFiltroSponsorsHechos(queryBase, sponsors);
        queryBase = AplicarFiltroGruposProductoHechos(queryBase, grupoProducto);
        queryBase = AplicarFiltroVendedoresHechos(queryBase, vendedores);
        queryBase = AplicarFiltrosDinamicosHechos(queryBase, filtrosDinamicos);
        return queryBase;
    }

    /// <summary>
    /// Aplica el filtro de grupos de producto directamente sobre la consulta de HechosContratos
    /// </summary>
    /// <param name="queryBase">Consulta base de HechosContratos</param>
    /// <param name="gruposProducto">Lista de IDs de grupos de producto a filtrar</param>
    /// <returns>Consulta con el filtro de grupos de producto aplicado</returns>
    private static IQueryable<HechoContrato> AplicarFiltroGruposProductoHechos(IQueryable<HechoContrato> queryBase, List<string>? gruposProducto)
    {
        var idsValidos = ParsearIdsShort(gruposProducto);
        if (idsValidos.Count == 0)
            return queryBase;
        return queryBase.Where(x => x.IdGrupoProducto != null && idsValidos.Contains(x.IdGrupoProducto.Value));
    }

    /// <summary>
    /// Aplica el filtro de productos directamente sobre la consulta de HechosContratos
    /// </summary>
    /// <param name="queryBase">Consulta base de HechosContratos</param>
    /// <param name="productos">Lista de IDs de productos a filtrar</param>
    /// <returns>Consulta con el filtro de productos aplicado</returns>
    private static IQueryable<HechoContrato> AplicarFiltroProductosHechos(IQueryable<HechoContrato> queryBase, List<string>? productos)
    {
        var idsProductos = ParsearIdsInt(productos);
        if (idsProductos.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdProducto != null && idsProductos.Contains(x.IdProducto.Value));
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica el filtro de planes directamente sobre la consulta de HechosContratos.
    /// Usa ID_PLAN o ID_PLAN_PRODUCTO según disponibilidad.
    /// </summary>
    /// <param name="queryBase">Consulta base de HechosContratos</param>
    /// <param name="planes">Lista de IDs de planes a filtrar</param>
    /// <returns>Consulta con el filtro de planes aplicado</returns>
    private static IQueryable<HechoContrato> AplicarFiltroPlanesHechos(IQueryable<HechoContrato> queryBase, List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            queryBase = queryBase.Where(x =>
                x.IdPlan != null && idsPlanes.Contains(x.IdPlan.Value));
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica el filtro de sponsors directamente sobre la consulta de HechosContratos
    /// </summary>
    /// <param name="queryBase">Consulta base de HechosContratos</param>
    /// <param name="sponsors">Lista de IDs de sponsors a filtrar</param>
    /// <returns>Consulta con el filtro de sponsors aplicado</returns>
    private static IQueryable<HechoContrato> AplicarFiltroSponsorsHechos(IQueryable<HechoContrato> queryBase, List<string>? sponsors)
    {
        var idsSponsors = ParsearIdsShort(sponsors);
        if (idsSponsors.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdSponsor != null && idsSponsors.Contains(x.IdSponsor.Value));
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica el filtro de vendedores directamente sobre la consulta de HechosContratos
    /// </summary>
    /// <param name="queryBase">Consulta base de HechosContratos</param>
    /// <param name="vendedores">Lista de IDs de vendedores a filtrar</param>
    /// <returns>Consulta con el filtro de vendedores aplicado</returns>
    private static IQueryable<HechoContrato> AplicarFiltroVendedoresHechos(IQueryable<HechoContrato> queryBase, List<string>? vendedores)
    {
        var idsVendedores = ParsearIdsShort(vendedores);
        if (idsVendedores.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdVendedor != null && idsVendedores.Contains(x.IdVendedor.Value));
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica los filtros dinámicos basados en JSON directamente sobre la consulta de HechosContratos
    /// </summary>
    /// <param name="queryBase">Consulta base de HechosContratos</param>
    /// <param name="filtrosDinamicos">Diccionario con los filtros dinámicos a aplicar</param>
    /// <returns>Consulta con los filtros dinámicos aplicados</returns>
    private static IQueryable<HechoContrato> AplicarFiltrosDinamicosHechos(
        IQueryable<HechoContrato> queryBase,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        // En Fabric se recomienda usar preferirLike: true para evitar problemas con JSON_VALUE y TRY_CAST
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(queryBase, filtrosDinamicos, x => x.IdJson, null, preferirLike: true);
    }

    /// <summary>
    /// Cuenta los registros únicos de HechosContratos que coinciden con los filtros aplicados
    /// </summary>
    /// <param name="queryHechos">Consulta de HechosContratos con filtros aplicados</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Número total de registros únicos</returns>
    private static async Task<int> ContarRegistrosHechos(IQueryable<HechoContrato> queryHechos, CancellationToken cancellationToken)
    {
        // IMPORTANTE: Proyectar solo el ID PRIMERO para evitar que EF Core intente seleccionar todas las columnas
        // Esto es crítico cuando hay JOINs porque EF Core puede intentar incluir columnas de todas las tablas
        var ids = queryHechos.Select(h => h.IdClientePlanProducto);
        return await ids.CountAsync(cancellationToken);
    }

    /// <summary>
    /// Deduplica la lista por IdClientePlanProducto manteniendo la primera aparición de cada uno.
    /// Evita que los LEFT JOINs con tablas sin clave (MetricasPagos, etc.) generen más filas que el conteo de hechos.
    /// </summary>
    private static List<ReporteTotalItemDto> DeduplicarPorIdClientePlanProducto(List<ReporteTotalItemDto> datos)
    {
        if (datos == null || datos.Count == 0)
            return new List<ReporteTotalItemDto>();
        return datos.DistinctBy(d => d.IdClientePlanProducto).ToList();
    }

    /// <summary>
    /// Obtiene los IDs distintos de <c>IdClientePlanProducto</c> desde <c>HechosContratosPagos</c>,
    /// aplicando los filtros de fecha y negocio del request sin ejecutar los JOINs de métricas.
    /// Se usa como primera fase de la exportación FechaCobro para evitar Skip/Take sobre JOINs pesados.
    /// </summary>
    private static async Task<List<int>> ObtenerIdsOrdenadosFechaCobroAsync(
        ReportesDbContext context,
        ReporteTotalExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        CancellationToken cancellationToken)
    {
        var query = context.HechosContratosPagos.AsNoTracking()
            .Where(x => x.IdClientePlanProducto != null);

        if (fechaDesde.HasValue)
            query = query.Where(x => x.FechaPagada != null && x.FechaPagada >= fechaDesde.Value && x.FechaPagada < fechaHastaExclusiva);
        else
            query = query.Where(x => x.FechaPagada != null && x.FechaPagada < fechaHastaExclusiva);

        query = AplicarTodosLosFiltrosPagosCobro(query, request);

        return await query
            .Select(x => x.IdClientePlanProducto!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Aplica los filtros de negocio directamente sobre <c>HechosContratosPagos</c>,
    /// espejando la lógica de <see cref="AplicarTodosLosFiltrosComunes"/> para la fase liviana de IDs.
    /// </summary>
    private static IQueryable<HechoContratoPago> AplicarTodosLosFiltrosPagosCobro(
        IQueryable<HechoContratoPago> query,
        ReporteTotalExportarRequest request)
    {
        var idsProductos = ParsearIdsInt(request.Productos);
        if (idsProductos.Count > 0)
            query = query.Where(x => x.IdProducto != null && idsProductos.Contains(x.IdProducto.Value));

        var idsPlanes = ParsearIdsInt(request.Planes);
        if (idsPlanes.Count > 0)
            query = query.Where(x => x.IdPlan != null && idsPlanes.Contains(x.IdPlan.Value));

        var idsSponsors = ParsearIdsShort(request.Sponsors);
        if (idsSponsors.Count > 0)
            query = query.Where(x => x.IdSponsor != null && idsSponsors.Contains(x.IdSponsor.Value));

        var idsGrupos = ParsearIdsShort(request.GrupoProducto);
        if (idsGrupos.Count > 0)
            query = query.Where(x => x.IdGrupoProducto != null && idsGrupos.Contains(x.IdGrupoProducto.Value));

        var idsVendedores = ParsearIdsShort(request.Vendedores);
        if (idsVendedores.Count > 0)
            query = query.Where(x => x.IdVendedor != null && idsVendedores.Contains(x.IdVendedor.Value));

        query = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, request.FiltrosDinamicos, x => x.IdJson, null, preferirLike: true);

        return query;
    }

    /// <summary>
    /// Construye la consulta con JOINs para exportación FechaCobro filtrada por un lote de IDs.
    /// Cada llamada debe usar su propio <see cref="ReportesDbContext"/> (sin compartir entre hilos).
    /// </summary>
    private static IQueryable<JoinResult> ConstruirQueryPorIdsParaExportarFechaCobro(
        ReportesDbContext context,
        IReadOnlyList<int> idsLote)
    {
        return ConstruirQueryFechaCobroConJoins(context)
            .Where(x => x.hechos.IdClientePlanProducto != null && idsLote.Contains(x.hechos.IdClientePlanProducto.Value))
            .OrderByDescending(x => x.hechos.FechaPagada ?? DateTime.MinValue);
    }

    /// <summary>
    /// Materializa el export FechaCobro en lotes de IDs con hasta <see cref="GradoParalelismoMaximoExportacionTotales"/>
    /// consultas concurrentes, cada una con su propio contexto EF.
    /// Usa <c>WHERE IN (ids)</c> en lugar de <c>OFFSET/FETCH</c> para evitar full-scan + sort por cada página.
    /// </summary>
    private async Task<List<ReporteTotalItemDto>> ExportarTotalesFechaCobroPorLotesEnParaleloAsync(
        List<int> idsOrdenados,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (idsOrdenados.Count + TamanoPaginaExportacionTotales - 1) / TamanoPaginaExportacionTotales;
        var resultadosPorPagina = new List<ReporteTotalItemDto>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionTotales,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionTotales;
                var cantidad = Math.Min(TamanoPaginaExportacionTotales, idsOrdenados.Count - inicio);
                var lote = idsOrdenados.GetRange(inicio, cantidad);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryPorIds = ConstruirQueryPorIdsParaExportarFechaCobro(contextPagina, lote);
                var datosPagina = await ProyectarYMaterializarDatosAsync(queryPorIds, ct) ?? new List<ReporteTotalItemDto>();
                resultadosPorPagina[indicePagina] = datosPagina;
            });

        return resultadosPorPagina.SelectMany(static p => p).ToList();
    }

    /// <summary>
    /// Construye la consulta con joins para exportación FechaVenta, filtrada por un lote de identificadores de hecho.
    /// Cada llamada debe usar su propio <see cref="ReportesDbContext"/> (sin compartir entre hilos).
    /// </summary>
    private static IQueryable<JoinResult> ConstruirQueryPorIdsParaExportarFechaVenta(
        ReportesDbContext context,
        ReporteTotalExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        IReadOnlyList<int> idsLote)
    {
        var queryBase = ConstruirQueryBaseConJoins(context);
        queryBase = AplicarFiltroFecha(queryBase, request.TipoFecha, fechaDesde, fechaHastaExclusiva);
        queryBase = AplicarTodosLosFiltros(queryBase, request);
        return queryBase
            .Where(x => x.hechos.IdClientePlanProducto != null && idsLote.Contains(x.hechos.IdClientePlanProducto.Value))
            .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);
    }

    /// <summary>
    /// Materializa el export FechaVenta en páginas de <see cref="TamanoPaginaExportacionTotales"/>,
    /// con hasta <see cref="GradoParalelismoMaximoExportacionTotales"/> consultas concurrentes,
    /// cada una con su propio contexto EF.
    /// </summary>
    private async Task<List<ReporteTotalItemDto>> ExportarTotalesFechaVentaPorLotesEnParaleloAsync(
        ReporteTotalExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        List<int> idsOrdenados,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (idsOrdenados.Count + TamanoPaginaExportacionTotales - 1) / TamanoPaginaExportacionTotales;
        var resultadosPorPagina = new List<ReporteTotalItemDto>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionTotales,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionTotales;
                var cantidad = Math.Min(TamanoPaginaExportacionTotales, idsOrdenados.Count - inicio);
                var lote = idsOrdenados.GetRange(inicio, cantidad);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryPorIds = ConstruirQueryPorIdsParaExportarFechaVenta(
                    contextPagina, request, fechaDesde, fechaHastaExclusiva, lote);
                var datosPagina = await ProyectarYMaterializarDatosAsync(queryPorIds, ct) ?? new List<ReporteTotalItemDto>();
                resultadosPorPagina[indicePagina] = datosPagina;
            });

        return resultadosPorPagina.SelectMany(static p => p).ToList();
    }

    /// <summary>
    /// Obtiene los registros de FechaVenta cuyo <c>IdClientePlanProducto</c> es NULL,
    /// aplicando los mismos filtros de fecha y negocio que el flujo principal.
    /// Son registros válidos que no pueden participar en el batch por IDs pero deben incluirse en la exportación.
    /// </summary>
    private async Task<List<ReporteTotalItemDto>> ExportarRegistrosSinIdFechaVentaAsync(
        ReporteTotalExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        CancellationToken cancellationToken)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = ConstruirQueryBaseConJoins(context);
        query = AplicarFiltroFecha(query, request.TipoFecha, fechaDesde, fechaHastaExclusiva);
        query = AplicarTodosLosFiltros(query, request);
        query = query.Where(x => x.hechos.IdClientePlanProducto == null);
        return await ProyectarYMaterializarDatosAsync(query, cancellationToken) ?? new List<ReporteTotalItemDto>();
    }

    /// <summary>
    /// Proyecta y materializa los datos desde la consulta LINQ a DTOs, procesando campos dinámicos.
    /// Este método elimina la duplicación entre ObtenerDatosPaginados y ConsultarTotalesParaExportarAsync.
    /// </summary>
    private static async Task<List<ReporteTotalItemDto>> ProyectarYMaterializarDatosAsync(
        IQueryable<JoinResult> queryOrdenada,
        CancellationToken cancellationToken)
    {
        var datosConJson = await MaterializarDatosDesdeBdAsync(queryOrdenada, cancellationToken);
        return TotalRepositorioProyeccionHelper.ConvertirDatosConJsonADtos(datosConJson ?? new List<TotalRepositorioProyeccionHelper.DatosMaterializados>());
    }

    /// <summary>
    /// Materializa los datos desde la base de datos proyectando a tipo anónimo.
    /// IMPORTANTE: La proyección debe ser inline para que EF Core pueda traducirla a SQL.
    /// </summary>
    private static async Task<List<TotalRepositorioProyeccionHelper.DatosMaterializados>> MaterializarDatosDesdeBdAsync(
        IQueryable<JoinResult> queryOrdenada,
        CancellationToken cancellationToken)
    {
        return await queryOrdenada
            .Select(x => TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(x))
            .ToListAsync(cancellationToken);
    }

}
