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
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Tipo interno que representa el resultado del join de todas las tablas
    /// Solo incluye las propiedades de HechoContrato que realmente existen en la base de datos
    /// </summary>
    internal sealed class JoinResult
    {
        public HechoContratoProyectado hechos { get; set; } = null!;
        public DimCliente? cli { get; set; }
        public DimEjecutivo? eje { get; set; }
        public DimProducto? pro { get; set; }
        public DimTitular? tit { get; set; }
        public MetricaPago? pag { get; set; }
        public MetricaServicio? serv { get; set; }
        public MetricaDevolucion? dev { get; set; }
    }

    /// <summary>
    /// Proyección de HechoContrato con solo las columnas que existen en la base de datos
    /// </summary>
    internal sealed class HechoContratoProyectado
    {
        public int? IdClientePlanProducto { get; set; }
        public int? IdCliente { get; set; }
        public short? IdVendedor { get; set; }
        public int? IdProducto { get; set; }
        public int? IdPlanProducto { get; set; }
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
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var (fechaDesde, fechaHastaExclusiva) = ConvertirFechas(request.FechaDesde, request.FechaHasta);
            
            // Construir consulta de conteo directamente desde HechosContratos para evitar problemas de traducción
            var queryHechosParaContar = context.HechosContratos.AsNoTracking();
            queryHechosParaContar = AplicarFiltroFechaHechos(queryHechosParaContar, request.TipoFecha, fechaDesde, fechaHastaExclusiva, context);
            queryHechosParaContar = AplicarTodosLosFiltrosHechos(queryHechosParaContar, request);
            var totalRegistros = await ContarRegistrosHechos(queryHechosParaContar, cancellationToken);
            
            // Construir consulta completa con JOINs para los datos
            var queryBase = ConstruirQueryBaseConJoins(context);
            queryBase = AplicarFiltroFecha(queryBase, request.TipoFecha, fechaDesde, fechaHastaExclusiva);
            queryBase = AplicarTodosLosFiltros(queryBase, request);
            var datos = await ObtenerDatosPaginados(queryBase, pagina, tamanoPagina, cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar totales",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new InvalidOperationException("Error al consultar totales. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Consulta todos los registros que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, tipo fecha, zonificación, etc.)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems para exportar</returns>
    public async Task<List<ReporteTotalItemDto>> ConsultarTotalesParaExportarAsync(
        ReporteTotalExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var (fechaDesde, fechaHastaExclusiva) = ConvertirFechas(request.FechaDesde, request.FechaHasta);
            var queryBase = ConstruirQueryBaseConJoins(context);
            queryBase = AplicarFiltroFecha(queryBase, request.TipoFecha, fechaDesde, fechaHastaExclusiva);
            queryBase = AplicarTodosLosFiltros(queryBase, request);

            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

            return await ProyectarYMaterializarDatosAsync(queryOrdenada, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar totales para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new InvalidOperationException("Error al consultar totales para exportar. Ver excepción interna para más detalles.", ex);
        }
    }


    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();

        return valores
            .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
            .Select(p => int.Parse(p))
            .ToList();
    }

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
    /// Construye la consulta base con todos los JOINs necesarios para el Reporte Total.
    /// Equivalente al SQL corregido:
    /// FROM sl_rp_hechos_contratos HECHOS
    /// LEFT JOIN sl_rp_dim_clientes CLI ON HECHOS.ID_CLIENTE = CLI.ID_CLIENTE
    /// LEFT JOIN sl_rp_dim_ejecutivos EJE ON HECHOS.ID_VENDEDOR = EJE.ID_VENDEDOR
    /// LEFT JOIN sl_rp_dim_productos PRO ON HECHOS.ID_PRODUCTO = PRO.ID_PRODUCTO AND HECHOS.ID_PLAN_PRODUCTO = PRO.ID_PLAN_PRODUCTO
    /// LEFT JOIN sl_rp_dim_titulares TIT ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = TIT.ID_CLIENTE_PLAN_PRODUCTO
    /// LEFT JOIN sl_rp_metricas_pagos PAGOS ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = PAGOS.ID_CLIENTE_PLAN_PRODUCTO
    /// LEFT JOIN sl_rp_metricas_servicio SERV ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = SERV.ID_CLIENTE_PLAN_PRODUCTO
    /// LEFT JOIN sl_rp_metricas_devolucion DEV ON HECHOS.ID_CLIENTE_PLAN_PRODUCTO = DEV.ID_CLIENTE_PLAN_PRODUCTO
    /// </summary>
    private static IQueryable<JoinResult> ConstruirQueryBaseConJoins(ReportesDbContext context)
    {
        return from hechos in context.HechosContratos.AsNoTracking()
               // JOIN con DimClientes para datos del titular/cliente (TIPO_IDENTIFICACION, IDENTIFICACION_TITULAR, NOMBRE_TITULAR, NACIONALIDAD_TITULAR)
               join cliente in context.DimClientes 
                   on hechos.IdCliente equals cliente.IdCliente into clienteGroup
               from cli in clienteGroup.DefaultIfEmpty()
               // JOIN con DimEjecutivos para datos del vendedor (IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, CARGO_VENDEDOR)
               join ejecutivo in context.DimEjecutivos 
                   on hechos.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGroup
               from eje in ejecutivoGroup.DefaultIfEmpty()
               // JOIN con DimProductos para datos del producto/plan (PRODUCTO, PLAN_PRODUCTO, FECHA_ACTIVACION_PLAN)
               join producto in context.DimProductos 
                   on new { hechos.IdProducto, hechos.IdPlanProducto } 
                   equals new { IdProducto = producto.IdProducto, IdPlanProducto = producto.IdPlanProducto } 
                   into productoGroup
               from pro in productoGroup.DefaultIfEmpty()
               // JOIN con DimTitulares para datos del contratante (IDENTIFICACION_CONTRATANTE, NOMBRE_CONTRATANTE)
               join titular in context.DimTitulares 
                   on hechos.IdClientePlanProducto equals titular.IdClientePlanProducto into titularGroup
               from tit in titularGroup.DefaultIfEmpty()
               // JOIN con MetricasPagos para métricas financieras (CUOTAS_COBRADAS, CUOTAS_DEVUELTAS, FECHA_REAL_PRIMER_PAGO, FECHA_REAL_ULTIMO_PAGO)
               join pagos in context.MetricasPagos 
                   on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto into pagosGroup
               from pag in pagosGroup.DefaultIfEmpty()
               // JOIN con MetricasServicio para métricas de servicio (NUM_CITAS, NUM_QUEJAS)
               join servicio in context.MetricasServicio 
                   on hechos.IdClientePlanProducto equals servicio.IdClientePlanProducto into servicioGroup
               from serv in servicioGroup.DefaultIfEmpty()
               // JOIN con MetricasDevolucion para métricas de devolución (VALORES_DEVUELTOS, ULTIMA_FECHA_DEVOLUCION)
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
                       IdPlanProducto = hechos.IdPlanProducto,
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
                       Sponsor = hechos.Sponsor
                   },
                   cli = cli, 
                   eje = eje, 
                   pro = pro, 
                   tit = tit, 
                   pag = pag, 
                   serv = serv, 
                   dev = dev 
               };
    }

    private static (DateTime? fechaDesde, DateTime fechaHastaExclusiva) ConvertirFechas(string? fechaDesdeStr, string fechaHastaStr)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(fechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(fechaDesdeStr) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        }

        var fechaHasta = Formato.StringToDateTime(fechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        return (fechaDesde, fechaHastaExclusiva);
    }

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
                return queryBase.Where(x => x.hechos.CmpFechaVenta >= fechaDesde.Value && x.hechos.CmpFechaVenta < fechaHastaExclusiva);
            }
            else
            {
                return queryBase.Where(x => x.hechos.CmpFechaVenta < fechaHastaExclusiva);
            }
        }
        
        if (tipoFecha == TipoFecha.FechaCobro)
        {
            // IMPORTANTE: MetricaPago es una entidad sin clave (keyless)
            // Verificamos directamente que la propiedad FechaRealPrimerPago no sea null
            // EF Core traducirá esto correctamente a SQL verificando si el LEFT JOIN devolvió un valor
            // El operador ?. permite null-safety y EF Core lo traduce correctamente a SQL
            if (fechaDesde.HasValue)
            {
                return queryBase.Where(x => x.pag != null && x.pag.FechaRealPrimerPago != null && x.pag.FechaRealPrimerPago >= fechaDesde.Value && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
            }
            else
            {
                return queryBase.Where(x => x.pag != null && x.pag.FechaRealPrimerPago != null && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
            }
        }

        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarTodosLosFiltros(
        IQueryable<JoinResult> queryBase,
        ReporteTotalConsultaRequest request)
    {
        return AplicarTodosLosFiltrosComunes(
            queryBase,
            request.Productos,
            request.Planes,
            request.Sponsors,
            request.Vendedores,
            request.FiltrosDinamicos);
    }

    private static IQueryable<JoinResult> AplicarTodosLosFiltros(
        IQueryable<JoinResult> queryBase,
        ReporteTotalExportarRequest request)
    {
        return AplicarTodosLosFiltrosComunes(
            queryBase,
            request.Productos,
            request.Planes,
            request.Sponsors,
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
        List<string>? vendedores,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        queryBase = AplicarFiltroProductos(queryBase, productos);
        queryBase = AplicarFiltroPlanes(queryBase, planes);
        queryBase = AplicarFiltroSponsors(queryBase, sponsors);
        queryBase = AplicarFiltroVendedores(queryBase, vendedores);
        queryBase = AplicarFiltrosDinamicos(queryBase, filtrosDinamicos);
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroProductos(IQueryable<JoinResult> queryBase, List<string>? productos)
    {
        var idsProductos = ParsearIdsInt(productos);
        if (idsProductos.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hechos.IdProducto != null && idsProductos.Contains(x.hechos.IdProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroPlanes(IQueryable<JoinResult> queryBase, List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hechos.IdPlanProducto != null && idsPlanes.Contains(x.hechos.IdPlanProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroSponsors(IQueryable<JoinResult> queryBase, List<string>? sponsors)
    {
        var idsSponsors = ParsearIdsShort(sponsors);
        if (idsSponsors.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hechos.IdSponsor != null && idsSponsors.Contains(x.hechos.IdSponsor.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroVendedores(IQueryable<JoinResult> queryBase, List<string>? vendedores)
    {
        var idsVendedores = ParsearIdsShort(vendedores);
        if (idsVendedores.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hechos.IdVendedor != null && idsVendedores.Contains(x.hechos.IdVendedor.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltrosDinamicos(
        IQueryable<JoinResult> queryBase,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return queryBase;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                queryBase = queryBase.Where(x => x.hechos.IdJson != null && EF.Functions.Like(x.hechos.IdJson, pattern));
            }
        }
        return queryBase;
    }

    /// <summary>
    /// Aplica filtro de fecha directamente sobre HechosContratos para el conteo.
    /// </summary>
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
                return queryBase.Where(x => x.CmpFechaVenta >= fechaDesde.Value && x.CmpFechaVenta < fechaHastaExclusiva);
            }
            else
            {
                return queryBase.Where(x => x.CmpFechaVenta < fechaHastaExclusiva);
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
        ReporteTotalConsultaRequest request)
    {
        queryBase = AplicarFiltroProductosHechos(queryBase, request.Productos);
        queryBase = AplicarFiltroPlanesHechos(queryBase, request.Planes);
        queryBase = AplicarFiltroSponsorsHechos(queryBase, request.Sponsors);
        queryBase = AplicarFiltroVendedoresHechos(queryBase, request.Vendedores);
        queryBase = AplicarFiltrosDinamicosHechos(queryBase, request.FiltrosDinamicos);
        return queryBase;
    }

    private static IQueryable<HechoContrato> AplicarFiltroProductosHechos(IQueryable<HechoContrato> queryBase, List<string>? productos)
    {
        var idsProductos = ParsearIdsInt(productos);
        if (idsProductos.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdProducto != null && idsProductos.Contains(x.IdProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<HechoContrato> AplicarFiltroPlanesHechos(IQueryable<HechoContrato> queryBase, List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdPlanProducto != null && idsPlanes.Contains(x.IdPlanProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<HechoContrato> AplicarFiltroSponsorsHechos(IQueryable<HechoContrato> queryBase, List<string>? sponsors)
    {
        var idsSponsors = ParsearIdsShort(sponsors);
        if (idsSponsors.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdSponsor != null && idsSponsors.Contains(x.IdSponsor.Value));
        }
        return queryBase;
    }

    private static IQueryable<HechoContrato> AplicarFiltroVendedoresHechos(IQueryable<HechoContrato> queryBase, List<string>? vendedores)
    {
        var idsVendedores = ParsearIdsShort(vendedores);
        if (idsVendedores.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdVendedor != null && idsVendedores.Contains(x.IdVendedor.Value));
        }
        return queryBase;
    }

    private static IQueryable<HechoContrato> AplicarFiltrosDinamicosHechos(
        IQueryable<HechoContrato> queryBase,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return queryBase;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                queryBase = queryBase.Where(x => x.IdJson != null && EF.Functions.Like(x.IdJson, pattern));
            }
        }
        return queryBase;
    }

    private static async Task<int> ContarRegistrosHechos(IQueryable<HechoContrato> queryHechos, CancellationToken cancellationToken)
    {
        // IMPORTANTE: Proyectar solo el ID PRIMERO para evitar que EF Core intente seleccionar todas las columnas
        // Esto es crítico cuando hay JOINs porque EF Core puede intentar incluir columnas de todas las tablas
        var ids = queryHechos.Select(h => h.IdClientePlanProducto);
        return await ids
            .Distinct()
            .CountAsync(cancellationToken);
    }

    private static async Task<List<ReporteTotalItemDto>> ObtenerDatosPaginados(
        IQueryable<JoinResult> queryBase,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var queryOrdenada = queryBase
            .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

        var queryPaginada = queryOrdenada
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina);

        return await ProyectarYMaterializarDatosAsync(queryPaginada, cancellationToken);
    }

    /// <summary>
    /// Proyecta y materializa los datos desde la consulta LINQ a DTOs, procesando campos dinámicos.
    /// Este método elimina la duplicación entre ObtenerDatosPaginados y ConsultarTotalesParaExportarAsync.
    /// </summary>
    private static async Task<List<ReporteTotalItemDto>> ProyectarYMaterializarDatosAsync(
        IQueryable<JoinResult> queryOrdenada,
        CancellationToken cancellationToken)
    {
        // Proyectar a tipo anónimo primero para que Entity Framework maneje correctamente los tipos de la BD
        var datosConJson = await queryOrdenada
            .Select(x => new
            {
                TipoIdentificacion = x.cli != null ? x.cli.TipoIdentificacion : null,
                Identificacion = x.cli != null ? x.cli.Identificacion : null,
                NombresApellidos = x.cli != null ? x.cli.NombresApellidos : null,
                NumeroCertificado = x.hechos.NumeroCertificado,
                Nacionalidad = x.cli != null ? x.cli.Nacionalidad : null,
                FormaPago = x.hechos.FormaPago,
                IdSucursal = x.hechos.IdSucursal,
                Sucursal = x.hechos.Sucursal,
                CedulaEjecutivo = x.eje != null ? x.eje.CedulaEjecutivo : null,
                EjecutivoSponsor = x.eje != null ? x.eje.EjecutivoSponsor : null,
                CargoEjecutivo = x.eje != null ? x.eje.CargoEjecutivo : null,
                CuotasCobradas = x.pag != null ? (x.pag.CuotasCobradas ?? 0) : 0,
                CuotasDevueltas = x.pag != null ? (x.pag.CuotasDevueltas ?? 0) : 0,
                FechaCoberturaDesde = x.hechos.FechaCoberturaDesde,
                FechaRealPrimerPago = x.pag != null ? x.pag.FechaRealPrimerPago : null,
                FechaRealUltimoPago = x.pag != null ? x.pag.FechaRealUltimoPago : null,
                Estado = x.hechos.Estado,
                Citas = x.serv != null ? (x.serv.Citas ?? 0) : 0,
                Quejas = x.serv != null ? (x.serv.Quejas ?? 0) : 0,
                FechaCoberturaHasta = x.hechos.FechaCoberturaHasta,
                FechaCancelacion = x.hechos.FechaCancelacion,
                MotivoCancelacion = x.hechos.MotivoCancelacion,
                TipoVenta = x.hechos.TipoVenta,
                CedulaTitularPagador = x.tit != null ? x.tit.CedulaTitularPagador : null,
                TitularPagador = x.tit != null ? x.tit.TitularPagador : null,
                Producto = x.pro != null ? x.pro.Producto : null,
                PlanProducto = x.pro != null ? x.pro.PlanProducto : null,
                FechaActivacionPlan = x.pro != null ? x.pro.FechaActivacionPlan : null,
                IdGrupoProducto = x.pro != null ? x.pro.IdGrupoProducto : null,
                CmpNombreGrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
                Sponsor = x.hechos.Sponsor,
                CmpFechaVenta = x.hechos.CmpFechaVenta,
                IdSponsor = x.hechos.IdSponsor,
                IdProducto = x.hechos.IdProducto,
                IdPlanProducto = x.hechos.IdPlanProducto,
                IdVendedor = x.hechos.IdVendedor,
                FechaDigitalizacion = x.hechos.FechaDigitalizacion,
                ValoresDevueltos = x.dev != null ? x.dev.ValoresDevueltos : null,
                UltimaFechaDevolucion = x.dev != null ? x.dev.UltimaFechaDevolucion : null,
                DescripcionJson = x.hechos.DescripcionJson
            })
            .ToListAsync(cancellationToken);
        
        // Convertir directamente a DTOs desde el tipo anónimo, procesando campos dinámicos
        // IMPORTANTE: Convertir short? a int? DESPUÉS de la materialización (en memoria) para evitar errores de conversión en EF Core
        return datosConJson.Select(x =>
        {
            var dto = new ReporteTotalItemDto
            {
                TipoIdentificacion = x.TipoIdentificacion,
                Identificacion = x.Identificacion,
                NombresApellidos = x.NombresApellidos,
                NumeroCertificado = x.NumeroCertificado,
                Nacionalidad = x.Nacionalidad,
                FormaPago = x.FormaPago,
                CedulaEjecutivo = x.CedulaEjecutivo,
                EjecutivoSponsor = x.EjecutivoSponsor,
                CargoEjecutivo = x.CargoEjecutivo,
                CuotasCobradas = x.CuotasCobradas,
                CuotasDevueltas = x.CuotasDevueltas,
                FechaCoberturaDesde = Formato.DateToString(x.FechaCoberturaDesde),
                FechaRealPrimerPago = x.FechaRealPrimerPago != null ? Formato.DateToString(x.FechaRealPrimerPago) : null,
                FechaRealUltimoPago = x.FechaRealUltimoPago != null ? Formato.DateToString(x.FechaRealUltimoPago) : null,
                Estado = x.Estado,
                Citas = x.Citas,
                Quejas = x.Quejas,
                FechaCoberturaHasta = Formato.DateToString(x.FechaCoberturaHasta),
                FechaCancelacion = Formato.DateToString(x.FechaCancelacion),
                MotivoCancelacion = x.MotivoCancelacion,
                TipoVenta = x.TipoVenta,
                CedulaTitularPagador = x.CedulaTitularPagador,
                TitularPagador = x.TitularPagador,
                Producto = x.Producto,
                PlanProducto = x.PlanProducto,
                FechaActivacionPlan = x.FechaActivacionPlan != null ? Formato.DateToString(x.FechaActivacionPlan) : null,
                FechaDigitalizacion = Formato.DateTimeToString(x.FechaDigitalizacion),
                ValoresDevueltos = x.ValoresDevueltos,
                UltimaFechaDevolucion = x.UltimaFechaDevolucion != null ? Formato.DateToString(x.UltimaFechaDevolucion) : null,
                DescripcionJson = x.DescripcionJson
            };
            
            var camposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(dto.DescripcionJson, null);
            dto.CamposDinamicos = camposDinamicos;
            return dto;
        }).ToList();
    }

}
