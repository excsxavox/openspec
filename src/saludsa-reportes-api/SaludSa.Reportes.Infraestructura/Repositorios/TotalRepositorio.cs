using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de totales usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class TotalRepositorio : ITotalRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<TotalRepositorio> _logger;

    /// <summary>
    /// Tipo interno que representa el resultado del join de todas las tablas
    /// Solo incluye las propiedades de HechoContrato que realmente se usan
    /// </summary>
    private sealed class JoinResult
    {
        public int? IdClientePlanProducto { get; set; }
        public int? IdCliente { get; set; }
        public short? IdVendedor { get; set; }
        public int? IdProducto { get; set; }
        public int? IdPlanProducto { get; set; }
        public int? IdSponsor { get; set; }
        public string? NumeroCertificado { get; set; }
        public DateTime? FechaCoberturaDesde { get; set; }
        public DateTime? FechaCoberturaHasta { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? Estado { get; set; }
        public string? TipoVenta { get; set; }
        public string? MotivoCancelacion { get; set; }
        public DateTime? FechaDigitalizacion { get; set; }
        public string? DescripcionJson { get; set; }
        public string? IdJson { get; set; }
        public DateTime? CmpFechaVenta { get; set; }
        
        public DimCliente? cli { get; set; }
        public DimEjecutivo? eje { get; set; }
        public DimProducto? pro { get; set; }
        public DimTitular? tit { get; set; }
        public MetricaPago? pag { get; set; }
        public MetricaServicio? serv { get; set; }
        public MetricaDevolucion? dev { get; set; }
    }

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public TotalRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<TotalRepositorio> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            var queryBase = ConstruirQueryBaseConJoins(context);
            queryBase = AplicarFiltroFecha(queryBase, request.TipoFecha, fechaDesde, fechaHastaExclusiva);
            queryBase = AplicarTodosLosFiltros(queryBase, request, _logger);

            var totalRegistros = await ContarRegistros(queryBase, cancellationToken);
            var datos = await ObtenerDatosPaginados(queryBase, pagina, tamanoPagina, cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar totales: {Mensaje}", mensaje);
            }
            throw;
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
            queryBase = AplicarTodosLosFiltros(queryBase, request, _logger);

            var queryOrdenada = queryBase
                .OrderByDescending(x => x.FechaCoberturaDesde ?? DateTime.MinValue);

            var dtos = await ProyectarADto(queryOrdenada).ToListAsync(cancellationToken);
            return ProcesarDtosDespuesMaterializar(dtos);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar totales para exportar: {Mensaje}", mensaje);
            }
            throw;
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

    private static IQueryable<JoinResult> ConstruirQueryBaseConJoins(ReportesDbContext context)
    {
        return from hechos in context.HechosContratos.AsNoTracking()
               join cliente in context.DimClientes 
                   on hechos.IdCliente equals cliente.IdCliente into clienteGroup
               from cli in clienteGroup.DefaultIfEmpty()
               join ejecutivo in context.DimEjecutivos 
                   on hechos.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGroup
               from eje in ejecutivoGroup.DefaultIfEmpty()
               join producto in context.DimProductos 
                   on new { hechos.IdProducto, hechos.IdPlanProducto } 
                   equals new { IdProducto = producto.IdProducto, IdPlanProducto = producto.IdPlanProducto } 
                   into productoGroup
               from pro in productoGroup.DefaultIfEmpty()
               join titular in context.DimTitulares 
                   on hechos.IdClientePlanProducto equals titular.IdClientePlanProducto into titularGroup
               from tit in titularGroup.DefaultIfEmpty()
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
                   IdClientePlanProducto = hechos.IdClientePlanProducto,
                   IdCliente = hechos.IdCliente,
                   IdVendedor = hechos.IdVendedor,
                   IdProducto = hechos.IdProducto,
                   IdPlanProducto = hechos.IdPlanProducto,
                   IdSponsor = hechos.IdSponsor,
                   NumeroCertificado = hechos.NumeroCertificado,
                   FechaCoberturaDesde = hechos.FechaCoberturaDesde,
                   FechaCoberturaHasta = hechos.FechaCoberturaHasta,
                   FechaCancelacion = hechos.FechaCancelacion,
                   Estado = hechos.Estado,
                   TipoVenta = hechos.TipoVenta,
                   MotivoCancelacion = hechos.MotivoCancelacion,
                   FechaDigitalizacion = hechos.FechaDigitalizacion,
                   DescripcionJson = hechos.DescripcionJson,
                   IdJson = hechos.IdJson,
                   CmpFechaVenta = hechos.CmpFechaVenta,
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
                return queryBase.Where(x => x.CmpFechaVenta >= fechaDesde.Value && x.CmpFechaVenta < fechaHastaExclusiva);
            }
            else
            {
                return queryBase.Where(x => x.CmpFechaVenta < fechaHastaExclusiva);
            }
        }
        
        if (tipoFecha == TipoFecha.FechaCobro)
        {
            if (fechaDesde.HasValue)
            {
                return queryBase.Where(x => x.pag != null && x.pag.FechaRealPrimerPago >= fechaDesde.Value && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
            }
            else
            {
                return queryBase.Where(x => x.pag != null && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
            }
        }

        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarTodosLosFiltros(
        IQueryable<JoinResult> queryBase,
        ReporteTotalConsultaRequest request,
        ILogger<TotalRepositorio> logger)
    {
        queryBase = AplicarFiltroProductos(queryBase, request.Productos);
        queryBase = AplicarFiltroPlanes(queryBase, request.Planes);
        queryBase = AplicarFiltroSponsors(queryBase, request.Sponsors);
        queryBase = AplicarFiltroVendedores(queryBase, request.Vendedores);
        queryBase = AplicarFiltrosDinamicos(queryBase, request.FiltrosDinamicos, logger);
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarTodosLosFiltros(
        IQueryable<JoinResult> queryBase,
        ReporteTotalExportarRequest request,
        ILogger<TotalRepositorio> logger)
    {
        queryBase = AplicarFiltroProductos(queryBase, request.Productos);
        queryBase = AplicarFiltroPlanes(queryBase, request.Planes);
        queryBase = AplicarFiltroSponsors(queryBase, request.Sponsors);
        queryBase = AplicarFiltroVendedores(queryBase, request.Vendedores);
        queryBase = AplicarFiltrosDinamicos(queryBase, request.FiltrosDinamicos, logger);
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroProductos(IQueryable<JoinResult> queryBase, List<string>? productos)
    {
        var idsProductos = ParsearIdsInt(productos);
        if (idsProductos.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdProducto != null && idsProductos.Contains(x.IdProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroPlanes(IQueryable<JoinResult> queryBase, List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdPlanProducto != null && idsPlanes.Contains(x.IdPlanProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroSponsors(IQueryable<JoinResult> queryBase, List<string>? sponsors)
    {
        var idsSponsors = ParsearIdsInt(sponsors);
        if (idsSponsors.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdSponsor != null && idsSponsors.Contains(x.IdSponsor.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroVendedores(IQueryable<JoinResult> queryBase, List<string>? vendedores)
    {
        var idsVendedores = ParsearIdsShort(vendedores);
        if (idsVendedores.Count > 0)
        {
            queryBase = queryBase.Where(x => x.IdVendedor != null && idsVendedores.Contains(x.IdVendedor.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltrosDinamicos(
        IQueryable<JoinResult> queryBase,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        ILogger<TotalRepositorio> logger)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return queryBase;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, logger);
            if (pattern != null)
            {
                queryBase = queryBase.Where(x => x.IdJson != null && EF.Functions.Like(x.IdJson, pattern));
            }
        }
        return queryBase;
    }

    private static async Task<int> ContarRegistros(IQueryable<JoinResult> queryBase, CancellationToken cancellationToken)
    {
        return await queryBase
            .Select(x => x.IdClientePlanProducto)
            .CountAsync(cancellationToken);
    }

    private static async Task<List<ReporteTotalItemDto>> ObtenerDatosPaginados(
        IQueryable<JoinResult> queryBase,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var queryOrdenada = queryBase
            .OrderByDescending(x => x.FechaCoberturaDesde ?? DateTime.MinValue);

        var queryPaginada = queryOrdenada
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina);

        var dtos = await ProyectarADto(queryPaginada).ToListAsync(cancellationToken);
        return ProcesarDtosDespuesMaterializar(dtos);
    }

    private static IQueryable<ReporteTotalItemDto> ProyectarADto(IQueryable<JoinResult> query)
    {
        return query.Select(x => new ReporteTotalItemDto
        {
            // Campos dinámicos - se procesarán después de materializar
            DescripcionJson = x.DescripcionJson,
            CamposDinamicos = null, // Se procesará después de materializar
            
            // Datos Identificación
            TipoIdentificacion = ObtenerTipoIdentificacion(x.cli),
            Identificacion = ObtenerIdentificacion(x.cli),
            NombresApellidos = ObtenerNombresApellidos(x.cli),
            Apellidos = null, // Oculto - no se usa en Excel
            NumeroCertificado = x.NumeroCertificado,
            Nacionalidad = ObtenerNacionalidad(x.cli),
            FormaPago = null, // La columna FORMAPAGO no existe en la base de datos
            
            // Datos Comerciales
            CedulaEjecutivo = ObtenerCedulaEjecutivo(x.eje),
            EjecutivoSponsor = ObtenerEjecutivoSponsor(x.eje),
            CargoEjecutivo = ObtenerCargoEjecutivo(x.eje),
            
            // Métricas Financieras
            CuotasCobradas = ObtenerCuotasCobradas(x.pag),
            CuotasDevueltas = ObtenerCuotasDevueltas(x.pag),
            FechaCoberturaDesde = Formato.DateToString(x.FechaCoberturaDesde),
            FechaRealPrimerPago = ObtenerFechaRealPrimerPago(x.pag),
            FechaRealUltimoPago = ObtenerFechaRealUltimoPago(x.pag),
            
            // Estados y Fechas
            Estado = x.Estado,
            TipoVenta = x.TipoVenta,
            FechaCoberturaHasta = Formato.DateToString(x.FechaCoberturaHasta),
            FechaCancelacion = Formato.DateToString(x.FechaCancelacion),
            MotivoCancelacion = x.MotivoCancelacion,
            Citas = ObtenerCitas(x.serv),
            Quejas = ObtenerQuejas(x.serv),
            
            // Información Adicional
            CedulaTitularPagador = ObtenerCedulaTitularPagador(x.tit),
            TitularPagador = ObtenerTitularPagador(x.tit),
            Producto = ObtenerProducto(x.pro),
            PlanProducto = ObtenerPlanProducto(x.pro),
            FechaActivacionPlan = ObtenerFechaActivacionPlan(x.pro),
            
            // Otros
            FechaDigitalizacion = Formato.DateTimeToString(x.FechaDigitalizacion),
            ValoresDevueltos = ObtenerValoresDevueltos(x.dev),
            UltimaFechaDevolucion = ObtenerUltimaFechaDevolucion(x.dev)
        });
    }

    /// <summary>
    /// Procesa los DTOs después de materializarlos para agregar campos dinámicos y separar nombres/apellidos
    /// </summary>
    private static List<ReporteTotalItemDto> ProcesarDtosDespuesMaterializar(List<ReporteTotalItemDto> dtos)
    {
        foreach (var dto in dtos)
        {
            // Procesar campos dinámicos desde DescripcionJson
            if (!string.IsNullOrWhiteSpace(dto.DescripcionJson))
            {
                dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(dto.DescripcionJson);
            }
            
            // NombresApellidos se mantiene como está (nombre completo) - no se separa
            // Apellidos queda null y está oculto en Excel
        }
        
        return dtos;
    }

    // Métodos auxiliares para reducir complejidad cognitiva - solo propiedades simples
    private static string? ObtenerTipoIdentificacion(DimCliente? cli) => cli?.TipoIdentificacion;
    private static string? ObtenerIdentificacion(DimCliente? cli) => cli?.Identificacion;
    private static string? ObtenerNombresApellidos(DimCliente? cli) => cli?.NombresApellidos;
    private static string? ObtenerNacionalidad(DimCliente? cli) => cli?.Nacionalidad;
    private static string? ObtenerCedulaEjecutivo(DimEjecutivo? eje) => eje?.CedulaEjecutivo;
    private static string? ObtenerEjecutivoSponsor(DimEjecutivo? eje) => eje?.EjecutivoSponsor;
    private static string? ObtenerCargoEjecutivo(DimEjecutivo? eje) => eje?.CargoEjecutivo;
    private static long? ObtenerCuotasCobradas(MetricaPago? pag) => pag?.CuotasCobradas;
    private static long? ObtenerCuotasDevueltas(MetricaPago? pag) => pag?.CuotasDevueltas;
    private static string? ObtenerFechaRealPrimerPago(MetricaPago? pag) => pag != null ? Formato.DateToString(pag.FechaRealPrimerPago) : null;
    private static string? ObtenerFechaRealUltimoPago(MetricaPago? pag) => pag != null ? Formato.DateToString(pag.FechaRealUltimoPago) : null;
    private static long? ObtenerCitas(MetricaServicio? serv) => serv?.Citas;
    private static long? ObtenerQuejas(MetricaServicio? serv) => serv?.Quejas;
    private static string? ObtenerCedulaTitularPagador(DimTitular? tit) => tit?.CedulaTitularPagador;
    private static string? ObtenerTitularPagador(DimTitular? tit) => tit?.TitularPagador;
    private static string? ObtenerProducto(DimProducto? pro) => pro?.Producto;
    private static string? ObtenerPlanProducto(DimProducto? pro) => pro?.PlanProducto;
    private static string? ObtenerFechaActivacionPlan(DimProducto? pro) => pro != null ? Formato.DateToString(pro.FechaActivacionPlan) : null;
    private static decimal? ObtenerValoresDevueltos(MetricaDevolucion? dev) => dev?.ValoresDevueltos;
    private static string? ObtenerUltimaFechaDevolucion(MetricaDevolucion? dev) => dev != null ? Formato.DateToString(dev.UltimaFechaDevolucion) : null;

}
