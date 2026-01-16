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

            // Construir consulta con JOINs usando LINQ y aplicar todos los filtros directamente
            var queryBase = from hechos in context.HechosContratos.AsNoTracking()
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
                           select new { hechos, cli, eje, pro, tit, pag, serv, dev };

            // Aplicar filtro de fecha
            if (request.TipoFecha == TipoFecha.FechaVenta)
            {
                queryBase = queryBase.Where(x => x.hechos.CmpFechaVenta >= fechaDesde && x.hechos.CmpFechaVenta < fechaHastaExclusiva);
            }
            else if (request.TipoFecha == TipoFecha.FechaCobro)
            {
                queryBase = queryBase.Where(x => x.pag != null && x.pag.FechaRealPrimerPago >= fechaDesde && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
            }

            // Aplicar filtro de productos
            var idsProductos = ParsearIdsInt(request.Productos);
            if (idsProductos.Count > 0)
            {
                queryBase = queryBase.Where(x => x.hechos.IdProducto != null && idsProductos.Contains(x.hechos.IdProducto.Value));
            }

            // Aplicar filtro de planes
            var idsPlanes = ParsearIdsInt(request.Planes);
            if (idsPlanes.Count > 0)
            {
                queryBase = queryBase.Where(x => x.hechos.IdPlanProducto != null && idsPlanes.Contains(x.hechos.IdPlanProducto.Value));
            }

            // Aplicar filtro de sponsors
            var idsSponsors = ParsearIdsInt(request.Sponsors);
            if (idsSponsors.Count > 0)
            {
                queryBase = queryBase.Where(x => x.hechos.IdSponsor != null && idsSponsors.Contains(x.hechos.IdSponsor.Value));
            }

            // Aplicar filtro de vendedores
            var idsVendedores = ParsearIdsShort(request.Vendedores);
            if (idsVendedores.Count > 0)
            {
                queryBase = queryBase.Where(x => x.hechos.IdVendedor != null && idsVendedores.Contains(x.hechos.IdVendedor.Value));
            }

            // Aplicar filtros dinámicos
            if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Count > 0)
            {
                foreach (var filtro in request.FiltrosDinamicos)
                {
                    var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _logger);
                    if (pattern != null)
                    {
                        queryBase = queryBase.Where(x => x.hechos.IdJson != null && EF.Functions.Like(x.hechos.IdJson, pattern));
                    }
                }
            }

            // Optimización: Contar total usando proyección mínima (solo clave única)
            var totalRegistros = await queryBase
                .Select(x => x.hechos.IdClientePlanProducto)
                .CountAsync(cancellationToken);

            // Aplicar ordenamiento ANTES de la proyección
            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

            // Aplicar paginación
            var queryPaginada = queryOrdenada
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina);

            // Ahora proyectar al DTO
            var datos = await queryPaginada.Select(x => new ReporteTotalItemDto(
                // Datos Identificación
                x.cli != null ? x.cli.TipoIdentificacion : null,
                x.cli != null ? x.cli.Identificacion : null,
                x.cli != null ? x.cli.NombresApellidos : null,
                x.hechos.NumeroCertificado,
                x.cli != null ? x.cli.Nacionalidad : null,
                
                // Datos Comerciales
                x.eje != null ? x.eje.CedulaEjecutivo : null,
                x.eje != null ? x.eje.EjecutivoSponsor : null,
                x.eje != null ? x.eje.CargoEjecutivo : null,
                
                // Métricas Financieras
                x.pag != null ? (x.pag.CuotasCobradas ?? 0) : 0,
                x.pag != null ? (x.pag.CuotasDevueltas ?? 0) : 0,
                Formato.DateToString(x.hechos.FechaCoberturaDesde),
                x.pag != null ? Formato.DateToString(x.pag.FechaRealPrimerPago) : null,
                x.pag != null ? Formato.DateToString(x.pag.FechaRealUltimoPago) : null,
                
                // Estados y Fechas
                x.hechos.Estado,
                x.serv != null ? (x.serv.Citas ?? 0) : 0,
                x.serv != null ? (x.serv.Quejas ?? 0) : 0,
                Formato.DateToString(x.hechos.FechaCoberturaHasta),
                Formato.DateToString(x.hechos.FechaCancelacion),
                x.hechos.MotivoCancelacion,
                
                // Información Adicional
                x.hechos.TipoVenta,
                x.tit != null ? x.tit.CedulaTitularPagador : null,
                x.tit != null ? x.tit.TitularPagador : null,
                x.pro != null ? x.pro.Producto : null,
                x.pro != null ? x.pro.PlanProducto : null,
                x.pro != null ? Formato.DateToString(x.pro.FechaActivacionPlan) : null,
                
                // Otros
                Formato.DateTimeToString(x.hechos.FechaDigitalizacion),
                x.dev != null ? x.dev.ValoresDevueltos : null,
                x.dev != null ? Formato.DateToString(x.dev.UltimaFechaDevolucion) : null
            )).ToListAsync(cancellationToken);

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

            // Construir consulta con JOINs usando LINQ y aplicar todos los filtros directamente
            var queryBase = from hechos in context.HechosContratos.AsNoTracking()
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
                           select new { hechos, cli, eje, pro, tit, pag, serv, dev };

            // Aplicar filtro de fecha
            if (request.TipoFecha == TipoFecha.FechaVenta)
            {
                queryBase = queryBase.Where(x => x.hechos.CmpFechaVenta >= fechaDesde && x.hechos.CmpFechaVenta < fechaHastaExclusiva);
            }
            else if (request.TipoFecha == TipoFecha.FechaCobro)
            {
                queryBase = queryBase.Where(x => x.pag != null && x.pag.FechaRealPrimerPago >= fechaDesde && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
            }

            // Aplicar filtro de productos
            var idsProductos = ParsearIdsInt(request.Productos);
            if (idsProductos.Count > 0)
            {
                queryBase = queryBase.Where(x => x.hechos.IdProducto != null && idsProductos.Contains(x.hechos.IdProducto.Value));
            }

            // Aplicar filtro de planes
            var idsPlanes = ParsearIdsInt(request.Planes);
            if (idsPlanes.Count > 0)
            {
                queryBase = queryBase.Where(x => x.hechos.IdPlanProducto != null && idsPlanes.Contains(x.hechos.IdPlanProducto.Value));
            }

            // Aplicar filtro de sponsors
            var idsSponsors = ParsearIdsInt(request.Sponsors);
            if (idsSponsors.Count > 0)
            {
                queryBase = queryBase.Where(x => x.hechos.IdSponsor != null && idsSponsors.Contains(x.hechos.IdSponsor.Value));
            }

            // Aplicar filtro de vendedores
            var idsVendedores = ParsearIdsShort(request.Vendedores);
            if (idsVendedores.Count > 0)
            {
                queryBase = queryBase.Where(x => x.hechos.IdVendedor != null && idsVendedores.Contains(x.hechos.IdVendedor.Value));
            }

            // Aplicar filtros dinámicos
            if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Count > 0)
            {
                foreach (var filtro in request.FiltrosDinamicos)
                {
                    var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _logger);
                    if (pattern != null)
                    {
                        queryBase = queryBase.Where(x => x.hechos.IdJson != null && EF.Functions.Like(x.hechos.IdJson, pattern));
                    }
                }
            }

            // Aplicar ordenamiento ANTES de la proyección
            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

            // Proyectar al DTO
            var datos = await queryOrdenada.Select(x => new ReporteTotalItemDto(
                // Datos Identificación
                x.cli != null ? x.cli.TipoIdentificacion : null,
                x.cli != null ? x.cli.Identificacion : null,
                x.cli != null ? x.cli.NombresApellidos : null,
                x.hechos.NumeroCertificado,
                x.cli != null ? x.cli.Nacionalidad : null,
                
                // Datos Comerciales
                x.eje != null ? x.eje.CedulaEjecutivo : null,
                x.eje != null ? x.eje.EjecutivoSponsor : null,
                x.eje != null ? x.eje.CargoEjecutivo : null,
                
                // Métricas Financieras
                x.pag != null ? (x.pag.CuotasCobradas ?? 0) : 0,
                x.pag != null ? (x.pag.CuotasDevueltas ?? 0) : 0,
                Formato.DateToString(x.hechos.FechaCoberturaDesde),
                x.pag != null ? Formato.DateToString(x.pag.FechaRealPrimerPago) : null,
                x.pag != null ? Formato.DateToString(x.pag.FechaRealUltimoPago) : null,
                
                // Estados y Fechas
                x.hechos.Estado,
                x.serv != null ? (x.serv.Citas ?? 0) : 0,
                x.serv != null ? (x.serv.Quejas ?? 0) : 0,
                Formato.DateToString(x.hechos.FechaCoberturaHasta),
                Formato.DateToString(x.hechos.FechaCancelacion),
                x.hechos.MotivoCancelacion,
                
                // Información Adicional
                x.hechos.TipoVenta,
                x.tit != null ? x.tit.CedulaTitularPagador : null,
                x.tit != null ? x.tit.TitularPagador : null,
                x.pro != null ? x.pro.Producto : null,
                x.pro != null ? x.pro.PlanProducto : null,
                x.pro != null ? Formato.DateToString(x.pro.FechaActivacionPlan) : null,
                
                // Otros
                Formato.DateTimeToString(x.hechos.FechaDigitalizacion),
                x.dev != null ? x.dev.ValoresDevueltos : null,
                x.dev != null ? Formato.DateToString(x.dev.UltimaFechaDevolucion) : null
            )).ToListAsync(cancellationToken);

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
