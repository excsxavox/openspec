using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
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
    private readonly IMapper _mapper;

    /// <summary>
    /// Tipo interno que representa el resultado del join de todas las tablas
    /// </summary>
    private class JoinResult
    {
        public HechoContrato hechos { get; set; } = null!;
        public DimCliente? cli { get; set; }
        public DimEjecutivo? eje { get; set; }
        public DimProducto? pro { get; set; }
        public DimTitular? tit { get; set; }
        public MetricaPago? pag { get; set; }
        public MetricaServicio? serv { get; set; }
        public MetricaDevolucion? dev { get; set; }
    }

    public TotalRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<TotalRepositorio> logger,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<(List<ReporteTotalItemDto> Datos, int TotalRegistros)> ConsultarTotalesAsync(
        ReporteTotalConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
            var fechaHastaExclusiva = fechaHasta.AddDays(1);

            // Construir consulta con JOINs usando LINQ
            var queryBase = ConstruirQueryBaseCompleto(context);
            queryBase = AplicarFiltroFecha(queryBase, request.TipoFecha, fechaDesde, fechaHastaExclusiva);
            queryBase = AplicarFiltroProductos(queryBase, request.Productos);
            queryBase = AplicarFiltroPlanes(queryBase, request.Planes);
            queryBase = AplicarFiltroSponsors(queryBase, request.Sponsors);
            queryBase = AplicarFiltroVendedores(queryBase, request.Vendedores);
            queryBase = AplicarFiltrosDinamicos(queryBase, request.FiltrosDinamicos);

            // Optimización: Contar total usando proyección mínima (solo clave única)
            // Esto evita traer todos los campos de todas las tablas en los JOINs, mejorando significativamente el performance
            var totalRegistros = await queryBase.CountOptimizadoConClaveAsync(
                x => x.hechos.IdClientePlanProducto, 
                cancellationToken);

            // Aplicar ordenamiento ANTES de la proyección
            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

            // Aplicar paginación
            var queryPaginada = queryOrdenada
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina);

            // Ahora proyectar al DTO
            var datos = await queryPaginada
                .Select(x => new ReporteTotalItemDto(
                    // Datos Identificación
                    x.cli.TipoIdentificacion,
                    x.cli.Identificacion,
                    x.cli.NombresApellidos,
                    x.hechos.NumeroCertificado,
                    x.cli.Nacionalidad,
                    
                    // Datos Comerciales
                    x.eje.CedulaEjecutivo,
                    x.eje.EjecutivoSponsor,
                    x.eje.CargoEjecutivo,
                    
                    // Métricas Financieras
                    x.pag.CuotasCobradas ?? 0,
                    x.pag.CuotasDevueltas ?? 0,
                    Formato.DateToString(x.hechos.FechaCoberturaDesde),
                    Formato.DateToString(x.pag.FechaRealPrimerPago),
                    Formato.DateToString(x.pag.FechaRealUltimoPago),
                    
                    // Estados y Fechas
                    x.hechos.Estado,
                    x.serv.Citas ?? 0,
                    x.serv.Quejas ?? 0,
                    Formato.DateToString(x.hechos.FechaCoberturaHasta),
                    Formato.DateToString(x.hechos.FechaCancelacion),
                    x.hechos.MotivoCancelacion,
                    
                    // Información Adicional
                    x.hechos.TipoVenta,
                    x.tit.CedulaTitularPagador,
                    x.tit.TitularPagador,
                    x.pro.Producto,
                    x.pro.PlanProducto,
                    Formato.DateToString(x.pro.FechaActivacionPlan),
                    
                    // Otros
                    Formato.DateTimeToString(x.hechos.FechaDigitalizacion),
                    x.dev.ValoresDevueltos,
                    Formato.DateToString(x.dev.UltimaFechaDevolucion)
                ))
                .ToListAsync(cancellationToken);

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

    public async Task<List<ReporteTotalItemDto>> ConsultarTotalesParaExportarAsync(
        ReporteTotalExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
            var fechaHastaExclusiva = fechaHasta.AddDays(1);

            // Construir consulta con JOINs usando LINQ
            var queryBase = ConstruirQueryBaseCompleto(context);
            queryBase = AplicarFiltroFecha(queryBase, request.TipoFecha, fechaDesde, fechaHastaExclusiva);
            queryBase = AplicarFiltroProductos(queryBase, request.Productos);
            queryBase = AplicarFiltroPlanes(queryBase, request.Planes);
            queryBase = AplicarFiltroSponsors(queryBase, request.Sponsors);
            queryBase = AplicarFiltroVendedores(queryBase, request.Vendedores);
            queryBase = AplicarFiltrosDinamicos(queryBase, request.FiltrosDinamicos);

            // Aplicar ordenamiento ANTES de la proyección
            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

            // Proyectar al DTO
            var datos = await queryOrdenada
                .Select(x => new ReporteTotalItemDto(
                    // Datos Identificación
                    x.cli.TipoIdentificacion,
                    x.cli.Identificacion,
                    x.cli.NombresApellidos,
                    x.hechos.NumeroCertificado,
                    x.cli.Nacionalidad,
                    
                    // Datos Comerciales
                    x.eje.CedulaEjecutivo,
                    x.eje.EjecutivoSponsor,
                    x.eje.CargoEjecutivo,
                    
                    // Métricas Financieras
                    x.pag.CuotasCobradas ?? 0,
                    x.pag.CuotasDevueltas ?? 0,
                    Formato.DateToString(x.hechos.FechaCoberturaDesde),
                    Formato.DateToString(x.pag.FechaRealPrimerPago),
                    Formato.DateToString(x.pag.FechaRealUltimoPago),
                    
                    // Estados y Fechas
                    x.hechos.Estado,
                    x.serv.Citas ?? 0,
                    x.serv.Quejas ?? 0,
                    Formato.DateToString(x.hechos.FechaCoberturaHasta),
                    Formato.DateToString(x.hechos.FechaCancelacion),
                    x.hechos.MotivoCancelacion,
                    
                    // Información Adicional
                    x.hechos.TipoVenta,
                    x.tit.CedulaTitularPagador,
                    x.tit.TitularPagador,
                    x.pro.Producto,
                    x.pro.PlanProducto,
                    Formato.DateToString(x.pro.FechaActivacionPlan),
                    
                    // Otros
                    Formato.DateTimeToString(x.hechos.FechaDigitalizacion),
                    x.dev.ValoresDevueltos,
                    Formato.DateToString(x.dev.UltimaFechaDevolucion)
                ))
                .ToListAsync(cancellationToken);

            return datos;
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

    private static IQueryable<JoinResult> ConstruirQueryBaseCompleto(ReportesDbContext context)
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
               select new JoinResult { hechos = hechos, cli = cli, eje = eje, pro = pro, tit = tit, pag = pag, serv = serv, dev = dev };
    }

    private static IQueryable<JoinResult> AplicarFiltroFecha(
        IQueryable<JoinResult> queryBase,
        TipoFecha tipoFecha,
        DateTime fechaDesde,
        DateTime fechaHastaExclusiva)
    {
        if (tipoFecha == TipoFecha.FechaVenta)
        {
            return queryBase.Where(x => x.hechos.CmpFechaVenta >= fechaDesde && x.hechos.CmpFechaVenta < fechaHastaExclusiva);
        }
        else if (tipoFecha == TipoFecha.FechaCobro)
        {
            return queryBase.Where(x => x.pag != null && x.pag.FechaRealPrimerPago >= fechaDesde && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
        }
        return queryBase;
    }

    private static IQueryable<JoinResult> AplicarFiltroProductos(IQueryable<JoinResult> queryBase, List<string>? productos)
    {
        var idsValidos = ParsearIdsInt(productos);
        if (idsValidos.Count == 0)
            return queryBase;

        return queryBase.Where(x => x.hechos.IdProducto != null && idsValidos.Contains(x.hechos.IdProducto.Value));
    }

    private static IQueryable<JoinResult> AplicarFiltroPlanes(IQueryable<JoinResult> queryBase, List<string>? planes)
    {
        var idsValidos = ParsearIdsInt(planes);
        if (idsValidos.Count == 0)
            return queryBase;

        return queryBase.Where(x => x.hechos.IdPlanProducto != null && idsValidos.Contains(x.hechos.IdPlanProducto.Value));
    }

    private static IQueryable<JoinResult> AplicarFiltroSponsors(IQueryable<JoinResult> queryBase, List<string>? sponsors)
    {
        var idsValidos = ParsearIdsInt(sponsors);
        if (idsValidos.Count == 0)
            return queryBase;

        return queryBase.Where(x => x.hechos.IdSponsor != null && idsValidos.Contains(x.hechos.IdSponsor.Value));
    }

    private static IQueryable<JoinResult> AplicarFiltroVendedores(IQueryable<JoinResult> queryBase, List<string>? vendedores)
    {
        var idsValidos = ParsearIdsShort(vendedores);
        if (idsValidos.Count == 0)
            return queryBase;

        return queryBase.Where(x => x.hechos.IdVendedor != null && idsValidos.Contains(x.hechos.IdVendedor.Value));
    }

    private IQueryable<JoinResult> AplicarFiltrosDinamicos(IQueryable<JoinResult> queryBase, Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return queryBase;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _logger);
            if (pattern != null)
            {
                var patternValue = pattern; // Capturar en variable local para evitar problema con dynamic
                queryBase = queryBase.Where(x => x.hechos.IdJson != null && EF.Functions.Like(x.hechos.IdJson, patternValue));
            }
        }

        return queryBase;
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
}
