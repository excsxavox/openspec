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

            return (datos ?? new List<ReporteTotalItemDto>(), totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar totales",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message },
                    { "StackTrace", ex.StackTrace ?? "null" },
                    { "InnerException", ex.InnerException?.Message ?? "null" }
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
            fechaDesde = Formato.StringToDateTime(fechaDesdeStr) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        }

        var fechaHasta = Formato.StringToDateTime(fechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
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
    /// Aplica el filtro de planes a la consulta base
    /// </summary>
    /// <param name="queryBase">Consulta base a la que se aplicará el filtro</param>
    /// <param name="planes">Lista de IDs de planes a filtrar</param>
    /// <returns>Consulta con el filtro de planes aplicado</returns>
    private static IQueryable<JoinResult> AplicarFiltroPlanes(IQueryable<JoinResult> queryBase, List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hechos.IdPlanProducto != null && idsPlanes.Contains(x.hechos.IdPlanProducto.Value));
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
    /// Aplica el filtro de planes directamente sobre la consulta de HechosContratos
    /// </summary>
    /// <param name="queryBase">Consulta base de HechosContratos</param>
    /// <param name="planes">Lista de IDs de planes a filtrar</param>
    /// <returns>Consulta con el filtro de planes aplicado</returns>
    private static IQueryable<HechoContrato> AplicarFiltroPlanesHechos(IQueryable<HechoContrato> queryBase, List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdPlanProducto != null && idsPlanes.Contains(x.IdPlanProducto.Value));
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
        return await ids
            .Distinct()
            .CountAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene los datos paginados desde la consulta base con JOINs aplicando ordenamiento y paginación
    /// </summary>
    /// <param name="queryBase">Consulta base con JOINs y filtros aplicados</param>
    /// <param name="pagina">Número de página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de DTOs de ítems del reporte total paginados</returns>
    private static async Task<List<ReporteTotalItemDto>> ObtenerDatosPaginados(
        IQueryable<JoinResult> queryBase,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var queryOrdenada = queryBase
            .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

        var skip = (pagina - 1) * tamanoPagina;
        
        var queryPaginada = queryOrdenada
            .Skip(skip)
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
