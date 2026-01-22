using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Alertas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class AlertasRepositorio : IAlertasRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string MensajeRequestCamposRequeridos = "El request debe tener todos los campos requeridos especificados";
    
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Tipo interno que representa el resultado del join para cancelaciones cuota 01
    /// </summary>
    private sealed class JoinResultCancelacionesCuota01
    {
        public HechoContrato hecho { get; set; } = null!;
        public DimCliente? cli { get; set; }
        public DimProducto? pro { get; set; }
        public DimEjecutivo? eje { get; set; }
        public MetricaPago? pag { get; set; }
    }

    /// <summary>
    /// Tipo interno que representa el resultado del join para cancelaciones vendedor
    /// </summary>
    private sealed class JoinResultCancelacionesVendedor
    {
        public HechoContrato hecho { get; set; } = null!;
        public DimProducto? pro { get; set; }
        public DimEjecutivo? eje { get; set; }
        public MetricaPago? pag { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de devoluciones desde la tabla pre-agregada
    /// </summary>
    private sealed class DevolucionProyeccion
    {
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public decimal ValoresDevueltos { get; set; }
        public string? Estado { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public string? DescripcionJson { get; set; }
        public string? FechaUltimaDevolucion { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de cancelaciones cuota 01
    /// </summary>
    private sealed class CancelacionesCuota01ProyeccionIntermedia
    {
        public string? GrupoProducto { get; set; }
        public string? Producto { get; set; }
        public string? Plan { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public string? DireccionInmueble { get; set; }
        public DateTime? FechaVenta { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public decimal CuotasCobradas { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public string? Estado { get; set; }
        public string? DescripcionJson { get; set; }
    }

    public AlertasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    #region Filtros

    public async Task<ReporteAlertasFiltrosDto> ObtenerFiltrosAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Obtener Sponsors (Empresas)
            var sponsors = await context.DimProductos
                .Where(p => p.IdEmpresa != null && p.NombreEmpresa != null)
                .Select(p => new { p.IdEmpresa, p.NombreEmpresa })
                .Distinct()
                .OrderBy(s => s.NombreEmpresa)
                .Select(s => new SponsorFiltroDto(
                    s.IdEmpresa.ToString()!,
                    s.IdEmpresa.ToString()!,
                    s.NombreEmpresa!
                ))
                .ToListAsync(cancellationToken);

            // Obtener Grupos de Producto
            var gruposProducto = await context.DimProductos
                .Where(p => p.IdGrupoProducto != null && p.CmpNombreGrupoProducto != null)
                .Select(p => new
                {
                    p.IdGrupoProducto,
                    p.CmpNombreGrupoProducto
                })
                .Distinct()
                .OrderBy(g => g.CmpNombreGrupoProducto)
                .Select(g => new TipoProductoFiltroDto(
                    g.IdGrupoProducto.ToString()!,
                    g.CmpNombreGrupoProducto!
                ))
                .ToListAsync(cancellationToken);

            // Obtener Productos
            var productos = await context.DimProductos
                .Where(p => p.IdProducto != null && p.Producto != null)
                .Select(p => new
                {
                    p.IdProducto,
                    p.Producto,
                    p.IdGrupoProducto
                })
                .Distinct()
                .OrderBy(p => p.Producto)
                .Select(p => new ProductoFiltroDto(
                    p.IdProducto.ToString()!,
                    p.IdProducto.ToString()!,
                    p.Producto!,
                    p.IdGrupoProducto.ToString() ?? "0"
                ))
                .ToListAsync(cancellationToken);

            // Obtener Planes
            var planes = await context.DimProductos
                .Where(p => p.IdPlanProducto != null && p.PlanProducto != null)
                .Select(p => new
                {
                    p.IdPlanProducto,
                    p.PlanProducto,
                    p.IdProducto
                })
                .Distinct()
                .OrderBy(p => p.PlanProducto)
                .Select(p => new PlanFiltroDto(
                    p.IdPlanProducto.ToString()!,
                    p.IdPlanProducto.ToString()!,
                    p.PlanProducto!,
                    p.IdProducto.ToString() ?? "0"
                ))
                .ToListAsync(cancellationToken);

            // Obtener Vendedores
            var vendedores = await context.DimEjecutivos
                .Where(e => e.CedulaEjecutivo != null && e.EjecutivoSponsor != null)
                .Select(e => new
                {
                    e.IdVendedor,
                    e.CedulaEjecutivo,
                    e.EjecutivoSponsor,
                    e.CargoEjecutivo
                })
                .Distinct()
                .OrderBy(e => e.EjecutivoSponsor)
                .Take(1000) // Limitar a 1000 vendedores para performance
                .Select(e => new VendedorFiltroDto(
                    e.IdVendedor.ToString()!,
                    e.CedulaEjecutivo!,
                    e.EjecutivoSponsor!,
                    e.CargoEjecutivo
                ))
                .ToListAsync(cancellationToken);


            return new ReporteAlertasFiltrosDto(
                Sponsors: sponsors,
                GruposProducto: gruposProducto,
                Productos: productos,
                Planes: planes,
                Vendedores: vendedores
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener filtros de Alertas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    #endregion

    #region Re-ventas

    public async Task<(List<ReporteAlertasReventasItemDto> Datos, int TotalRegistros)> ConsultarReventasAsync(
        ReporteAlertasReventasConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var queryBase = ConstruirQueryReventas(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await queryBase.CountAsync(cancellationToken);
            
            // Obtener datos con DescripcionJson para procesar zonificación
            var datosConJson = await queryBase
                .OrderByDescending(x => x.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(x => new { 
                    Dto = new ReporteAlertasReventasItemDto
                    {
                        GrupoProducto = x.GrupoProducto,
                        Producto = null, // No disponible en la tabla
                        Plan = x.Plan,
                        IdentificacionTitular = x.IdentificacionTitular,
                        NombreTitular = x.NombreTitular,
                        DireccionInmueble = x.DireccionInmueble,
                        FechaVenta = x.FechaVenta.HasValue ? Formato.DateTimeToString(x.FechaVenta.Value) : null,
                        FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                        CuotasCobradas = x.CuotasCobradas.HasValue ? (int)x.CuotasCobradas.Value : 0,
                        IdentificacionVendedor = x.IdentificacionVendedor,
                        NombreVendedor = x.NombreVendedor,
                        Estado = x.Estado
                    },
                    DescripcionJson = x.DescripcionJson
                })
                .ToListAsync(cancellationToken);
            
            var datos = ProcesarReventasConZonificacion(
                datosConJson.Select(x => (x.Dto, x.DescripcionJson)).ToList());

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Re-ventas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteAlertasReventasItemDto>> ConsultarReventasParaExportarAsync(
        ReporteAlertasReventasExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            if (request.FechaHasta == null)
            {
                throw new ArgumentException(MensajeRequestCamposRequeridos, nameof(request));
            }

            var consultaRequest = new ReporteAlertasReventasConsultaRequest(
                TipoReporte: request.TipoReporte,
                request.FechaHasta,
                request.FechaDesde,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var queryBase = ConstruirQueryReventas(context, consultaRequest, fechaDesde, fechaHasta);
            
            // Obtener datos con DescripcionJson para procesar zonificación
            var datosConJson = await queryBase
                .OrderByDescending(x => x.FechaVenta)
                .Select(x => new { 
                    Dto = new ReporteAlertasReventasItemDto
                    {
                        GrupoProducto = x.GrupoProducto,
                        Producto = null, // No disponible en la tabla
                        Plan = x.Plan,
                        IdentificacionTitular = x.IdentificacionTitular,
                        NombreTitular = x.NombreTitular,
                        DireccionInmueble = x.DireccionInmueble,
                        FechaVenta = x.FechaVenta.HasValue ? Formato.DateTimeToString(x.FechaVenta.Value) : null,
                        FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                        CuotasCobradas = x.CuotasCobradas.HasValue ? (int)x.CuotasCobradas.Value : 0,
                        IdentificacionVendedor = x.IdentificacionVendedor,
                        NombreVendedor = x.NombreVendedor,
                        Estado = x.Estado
                    },
                    DescripcionJson = x.DescripcionJson
                })
                .ToListAsync(cancellationToken);
            
            return ProcesarReventasConZonificacion(
                datosConJson.Select(x => (x.Dto, x.DescripcionJson)).ToList());
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Re-ventas para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    private static IQueryable<AlertaVentaRepetida> ConstruirQueryReventas(
        ReportesDbContext context,
        ReporteAlertasReventasConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = context.AlertasVentasRepetidas.AsNoTracking().AsQueryable();

        // Aplicar filtros de fecha
        if (fechaDesde.HasValue)
        {
            query = query.Where(x => x.FechaVenta >= fechaDesde.Value);
        }
        query = query.Where(x => x.FechaVenta <= fechaHasta);

        // Aplicar filtros de sponsors
        if (request.Sponsors != null && request.Sponsors.Count > 0)
        {
            var sponsorIds = request.Sponsors
                .Where(s => short.TryParse(s, out _))
                .Select(short.Parse)
                .ToList();
            if (sponsorIds.Count > 0)
            {
                query = query.Where(x => x.IdSponsor != null && sponsorIds.Contains(x.IdSponsor.Value));
            }
        }

        // Aplicar filtros de grupos de producto
        if (request.GruposProducto != null && request.GruposProducto.Count > 0)
        {
            var grupoIds = request.GruposProducto
                .Where(g => short.TryParse(g, out _))
                .Select(short.Parse)
                .ToList();
            if (grupoIds.Count > 0)
            {
                query = query.Where(x => x.IdGrupoProducto != null && grupoIds.Contains(x.IdGrupoProducto.Value));
            }
        }

        // Aplicar filtros de planes
        if (request.Planes != null && request.Planes.Count > 0)
        {
            var planIds = request.Planes
                .Where(p => int.TryParse(p, out _))
                .Select(int.Parse)
                .ToList();
            if (planIds.Count > 0)
            {
                query = query.Where(x => x.IdPlan != null && planIds.Contains(x.IdPlan.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Count > 0)
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    query = query.Where(x => x.IdJson != null && EF.Functions.Like(x.IdJson, pattern));
                }
            }
        }

        return query;
    }

    /// <summary>
    /// Procesa los DTOs de reventas después de materializar para agregar campos dinámicos y zonificación concatenada
    /// </summary>
    private static List<ReporteAlertasReventasItemDto> ProcesarReventasConZonificacion(
        List<(ReporteAlertasReventasItemDto Dto, string? DescripcionJson)> datosConJson)
    {
        return datosConJson.Select(item =>
        {
            if (!string.IsNullOrWhiteSpace(item.DescripcionJson))
            {
                item.Dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(item.DescripcionJson, null);
                item.Dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(item.DescripcionJson, null);
            }
            return item.Dto;
        }).ToList();
    }

    private static string? FormatearFecha(DateTime? fecha) => fecha.HasValue ? Formato.DateTimeToString(fecha.Value) : null;

    #endregion

    #region Cancelaciones Cuota 0 y 1

    public async Task<(List<ReporteAlertasCancelacionesCuota01ItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesCuota01Async(
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var queryBase = ConstruirQueryCancelacionesCuota01(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await queryBase.CountAsync(cancellationToken);
            
            // Obtener datos con DescripcionJson para procesar zonificación
            var datosConJson = await queryBase
                .OrderByDescending(x => x.FechaCancelacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(x => new { 
                    Dto = new ReporteAlertasCancelacionesCuota01ItemDto
                    {
                        GrupoProducto = x.GrupoProducto,
                        Producto = null, // No disponible en la tabla
                        Plan = x.Plan,
                        IdentificacionTitular = x.IdentificacionTitular,
                        NombreTitular = x.NombreTitular,
                        DireccionInmueble = x.DireccionInmueble,
                        FechaVenta = x.FechaVenta.HasValue ? Formato.DateTimeToString(x.FechaVenta.Value) : null,
                        FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                        CuotasCobradas = x.CuotasCobradas.HasValue ? (int)x.CuotasCobradas.Value : 0,
                        IdentificacionVendedor = x.IdentificacionVendedor,
                        NombreVendedor = x.NombreVendedor,
                        Estado = x.Estado
                    },
                    DescripcionJson = x.DescripcionJson
                })
                .ToListAsync(cancellationToken);
            
            var datos = ProcesarCancelacionesCuota01ConZonificacion(
                datosConJson.Select(x => (x.Dto, x.DescripcionJson)).ToList());

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones Cuota 0-1",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteAlertasCancelacionesCuota01ItemDto>> ConsultarCancelacionesCuota01ParaExportarAsync(
        ReporteAlertasCancelacionesCuota01ExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            if (request.FechaHasta == null)
            {
                throw new ArgumentException(MensajeRequestCamposRequeridos, nameof(request));
            }

            var consultaRequest = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
                TipoReporte: request.TipoReporte,
                request.FechaHasta,
                request.FechaDesde,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var queryBase = ConstruirQueryCancelacionesCuota01(context, consultaRequest, fechaDesde, fechaHasta);
            
            // Obtener datos con DescripcionJson para procesar zonificación
            var datosConJson = await queryBase
                .OrderByDescending(x => x.FechaCancelacion)
                .Select(x => new { 
                    Dto = new ReporteAlertasCancelacionesCuota01ItemDto
                    {
                        GrupoProducto = x.GrupoProducto,
                        Producto = null, // No disponible en la tabla
                        Plan = x.Plan,
                        IdentificacionTitular = x.IdentificacionTitular,
                        NombreTitular = x.NombreTitular,
                        DireccionInmueble = x.DireccionInmueble,
                        FechaVenta = x.FechaVenta.HasValue ? Formato.DateTimeToString(x.FechaVenta.Value) : null,
                        FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                        CuotasCobradas = x.CuotasCobradas.HasValue ? (int)x.CuotasCobradas.Value : 0,
                        IdentificacionVendedor = x.IdentificacionVendedor,
                        NombreVendedor = x.NombreVendedor,
                        Estado = x.Estado
                    },
                    DescripcionJson = x.DescripcionJson
                })
                .ToListAsync(cancellationToken);
            
            return ProcesarCancelacionesCuota01ConZonificacion(
                datosConJson.Select(x => (x.Dto, x.DescripcionJson)).ToList());
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones Cuota 0-1 para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    private static IQueryable<AlertaCancelacionCuota01> ConstruirQueryCancelacionesCuota01(
        ReportesDbContext context,
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = context.AlertasCancelacionesCuota01.AsNoTracking().AsQueryable();

        // Aplicar filtros de fecha
        if (fechaDesde.HasValue)
        {
            query = query.Where(x => x.FechaCancelacion >= fechaDesde.Value);
        }
        query = query.Where(x => x.FechaCancelacion <= fechaHasta);

        // Aplicar filtros de sponsors
        if (request.Sponsors != null && request.Sponsors.Count > 0)
        {
            var sponsorIds = request.Sponsors
                .Where(s => short.TryParse(s, out _))
                .Select(short.Parse)
                .ToList();
            if (sponsorIds.Count > 0)
            {
                query = query.Where(x => x.IdSponsor != null && sponsorIds.Contains(x.IdSponsor.Value));
            }
        }

        // Aplicar filtros de grupos de producto
        if (request.GruposProducto != null && request.GruposProducto.Count > 0)
        {
            var grupoIds = request.GruposProducto
                .Where(g => short.TryParse(g, out _))
                .Select(short.Parse)
                .ToList();
            if (grupoIds.Count > 0)
            {
                query = query.Where(x => x.IdGrupoProducto != null && grupoIds.Contains(x.IdGrupoProducto.Value));
            }
        }

        // Aplicar filtros de planes
        if (request.Planes != null && request.Planes.Count > 0)
        {
            var planIds = request.Planes
                .Where(p => int.TryParse(p, out _))
                .Select(int.Parse)
                .ToList();
            if (planIds.Count > 0)
            {
                query = query.Where(x => x.IdPlan != null && planIds.Contains(x.IdPlan.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Count > 0)
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    query = query.Where(x => x.IdJson != null && EF.Functions.Like(x.IdJson, pattern));
                }
            }
        }

        return query;
    }

    private static IQueryable<JoinResultCancelacionesCuota01> ConstruirQueryBaseCancelacionesCuota01(
        ReportesDbContext context,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = from hecho in context.HechosContratos.AsNoTracking()
               join cliente in context.DimClientes.AsNoTracking()
                   on hecho.IdCliente equals cliente.IdCliente into clienteGrp
               from cli in clienteGrp.DefaultIfEmpty()
               join producto in context.DimProductos.AsNoTracking()
                   on hecho.IdProducto equals producto.IdProducto into productoGrp
               from pro in productoGrp.DefaultIfEmpty()
               join ejecutivo in context.DimEjecutivos.AsNoTracking()
                   on hecho.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGrp
               from eje in ejecutivoGrp.DefaultIfEmpty()
               join pago in context.MetricasPagos.AsNoTracking()
                   on hecho.IdClientePlanProducto equals pago.IdClientePlanProducto into pagoGrp
               from pag in pagoGrp.DefaultIfEmpty()
               where hecho.FechaCancelacion <= fechaHasta
                  && hecho.FechaCancelacion != null
                  && (pag.CuotasCobradas == null || pag.CuotasCobradas == 0 || pag.CuotasCobradas == 1)
               select new JoinResultCancelacionesCuota01 { hecho = hecho, cli = cli, pro = pro, eje = eje, pag = pag };
        
        // Si FechaDesde viene, aplicar filtro adicional
        if (fechaDesde.HasValue)
        {
            query = query.Where(x => x.hecho.FechaCancelacion >= fechaDesde.Value);
        }
        
        return query;
    }

    private static IQueryable<JoinResultCancelacionesCuota01> AplicarFiltrosCancelacionesCuota01(
        IQueryable<JoinResultCancelacionesCuota01> queryBase,
        ReporteAlertasCancelacionesCuota01ConsultaRequest request)
    {
        queryBase = AplicarFiltroSponsorsCancelacionesCuota01(queryBase, request.Sponsors);
        queryBase = AplicarFiltrosDinamicosCancelacionesCuota01(queryBase, request.FiltrosDinamicos);
        return queryBase;
    }

    private static IQueryable<ReporteAlertasCancelacionesCuota01ItemDto> ProyectarYOrdenarCancelacionesCuota01(
        IQueryable<JoinResultCancelacionesCuota01> queryBaseTyped)
    {
        var queryIntermedia = ProyectarCancelacionesCuota01Intermedia(queryBaseTyped);
        var queryOrdenada = queryIntermedia.OrderByDescending(x => x.FechaCancelacion);

        return ProyectarCancelacionesCuota01Final(queryOrdenada);
    }

    /// <summary>
    /// Proyecta los datos de cancelaciones cuota 01 desde el resultado del join a la estructura intermedia.
    /// Nota: La alta complejidad cognitiva se debe a las múltiples verificaciones null necesarias
    /// para entidades relacionadas (pro, cli, pag, eje) que son requeridas por Entity Framework Core
    /// para traducir correctamente las expresiones LINQ a SQL. Estas verificaciones no pueden simplificarse
    /// sin afectar la traducción de EF Core a consultas SQL eficientes.
    /// </summary>
    [SuppressMessage(
        "Major Code Smell",
        "S3776:Cognitive Complexity of methods should not be too high",
        Justification = "La complejidad se debe a múltiples verificaciones null necesarias para entidades relacionadas en LINQ to SQL. Estas verificaciones son requeridas por Entity Framework Core para traducir correctamente las expresiones a consultas SQL eficientes y no pueden simplificarse sin afectar la funcionalidad.")]
    private static IQueryable<CancelacionesCuota01ProyeccionIntermedia> ProyectarCancelacionesCuota01Intermedia(IQueryable<JoinResultCancelacionesCuota01> queryBaseTyped)
    {
        return queryBaseTyped.Select(x => new CancelacionesCuota01ProyeccionIntermedia
        {
            GrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
            Producto = x.pro != null ? x.pro.Producto : null,
            Plan = x.pro != null ? x.pro.PlanProducto : null,
            IdentificacionTitular = x.cli != null ? x.cli.Identificacion : null,
            NombreTitular = x.cli != null ? x.cli.NombresApellidos : null,
            DireccionInmueble = x.cli != null ? x.cli.Ciudad : null,
            FechaVenta = x.hecho.CmpFechaVenta,
            FechaCancelacion = x.hecho.FechaCancelacion,
            CuotasCobradas = (decimal)(x.pag!.CuotasCobradas ?? 0),
            IdentificacionVendedor = x.eje != null ? x.eje.CedulaEjecutivo : null,
            NombreVendedor = x.eje != null ? x.eje.EjecutivoSponsor : null,
            Estado = x.hecho.Estado,
            DescripcionJson = x.hecho.DescripcionJson
        });
    }

    private static IQueryable<ReporteAlertasCancelacionesCuota01ItemDto> ProyectarCancelacionesCuota01Final(IQueryable<CancelacionesCuota01ProyeccionIntermedia> queryIntermedia)
    {
        return queryIntermedia.Select(x => new ReporteAlertasCancelacionesCuota01ItemDto
        {
            GrupoProducto = x.GrupoProducto,
            Producto = x.Producto,
            Plan = x.Plan,
            IdentificacionTitular = x.IdentificacionTitular,
            NombreTitular = x.NombreTitular,
            DireccionInmueble = x.DireccionInmueble,
            FechaVenta = FormatearFecha(x.FechaVenta),
            FechaCancelacion = FormatearFecha(x.FechaCancelacion),
            CuotasCobradas = (int)x.CuotasCobradas,
            IdentificacionVendedor = x.IdentificacionVendedor,
            NombreVendedor = x.NombreVendedor,
            Estado = x.Estado
        });
    }

    /// <summary>
    /// Procesa los DTOs de cancelaciones cuota 01 después de materializar para agregar campos dinámicos y zonificación concatenada
    /// </summary>
    private static List<ReporteAlertasCancelacionesCuota01ItemDto> ProcesarCancelacionesCuota01ConZonificacion(
        List<(ReporteAlertasCancelacionesCuota01ItemDto Dto, string? DescripcionJson)> datosConJson)
    {
        return datosConJson.Select(item =>
        {
            if (!string.IsNullOrWhiteSpace(item.DescripcionJson))
            {
                item.Dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(item.DescripcionJson, null);
                item.Dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(item.DescripcionJson, null);
            }
            return item.Dto;
        }).ToList();
    }

    #endregion

    #region Cancelaciones por Vendedor

    public async Task<(List<ReporteAlertasCancelacionesVendedorItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesVendedorAsync(
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var queryBase = ConstruirQueryCancelacionesVendedor(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await queryBase.CountAsync(cancellationToken);
            
            // Obtener datos con DescripcionJson para procesar zonificación
            var datosConJson = await queryBase
                .OrderByDescending(x => x.NumeroVentas)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(x => new { 
                    Dto = new ReporteAlertasCancelacionesVendedorItemDto
                    {
                        GrupoProducto = x.GrupoProducto,
                        Producto = null, // No disponible en la tabla
                        Plan = x.Plan,
                        IdentificacionVendedor = x.IdentificacionVendedor,
                        NombreVendedor = x.NombreVendedor,
                        Sucursal = x.Sucursal,
                        NumVentas = x.NumeroVentas.HasValue ? (int)x.NumeroVentas.Value : 0,
                        CancelacionesCuota02 = x.NumeroCancelacionesCon02.HasValue ? (int)x.NumeroCancelacionesCon02.Value : 0,
                        CancelacionesCuota3Mas = x.NumeroCancelacionesCon3Mas.HasValue ? (int)x.NumeroCancelacionesCon3Mas.Value : 0
                    },
                    DescripcionJson = x.DescripcionJson,
                    Porcentaje02 = x.PorcentajeCancelacionesCon02,
                    Porcentaje3Mas = x.PorcentajeCancelacionesCon3Mas
                })
                .ToListAsync(cancellationToken);
            
            // Procesar porcentajes y zonificación
            var datos = datosConJson.Select(x =>
            {
                x.Dto.PorcentajeCancelacionesCuota02 = ParsearPorcentaje(x.Porcentaje02);
                x.Dto.PorcentajeCancelacionesCuota3Mas = ParsearPorcentaje(x.Porcentaje3Mas);
                
                if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
                {
                    x.Dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, null);
                    x.Dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(x.DescripcionJson, null);
                }
                
                return x.Dto;
            }).ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones por Vendedor",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteAlertasCancelacionesVendedorItemDto>> ConsultarCancelacionesVendedorParaExportarAsync(
        ReporteAlertasCancelacionesVendedorExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            if (request.FechaHasta == null)
            {
                throw new ArgumentException(MensajeRequestCamposRequeridos, nameof(request));
            }

            var consultaRequest = new ReporteAlertasCancelacionesVendedorConsultaRequest(
                TipoReporte: request.TipoReporte,
                request.FechaHasta,
                request.FechaDesde,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes,
                request.Vendedores)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var queryBase = ConstruirQueryCancelacionesVendedor(context, consultaRequest, fechaDesde, fechaHasta);
            
            // Obtener datos con DescripcionJson para procesar zonificación
            var datosConJson = await queryBase
                .OrderByDescending(x => x.NumeroVentas)
                .Select(x => new { 
                    Dto = new ReporteAlertasCancelacionesVendedorItemDto
                    {
                        GrupoProducto = x.GrupoProducto,
                        Producto = null, // No disponible en la tabla
                        Plan = x.Plan,
                        IdentificacionVendedor = x.IdentificacionVendedor,
                        NombreVendedor = x.NombreVendedor,
                        Sucursal = x.Sucursal,
                        NumVentas = x.NumeroVentas.HasValue ? (int)x.NumeroVentas.Value : 0,
                        CancelacionesCuota02 = x.NumeroCancelacionesCon02.HasValue ? (int)x.NumeroCancelacionesCon02.Value : 0,
                        CancelacionesCuota3Mas = x.NumeroCancelacionesCon3Mas.HasValue ? (int)x.NumeroCancelacionesCon3Mas.Value : 0
                    },
                    DescripcionJson = x.DescripcionJson,
                    Porcentaje02 = x.PorcentajeCancelacionesCon02,
                    Porcentaje3Mas = x.PorcentajeCancelacionesCon3Mas
                })
                .ToListAsync(cancellationToken);
            
            // Procesar porcentajes y zonificación
            return datosConJson.Select(x =>
            {
                x.Dto.PorcentajeCancelacionesCuota02 = ParsearPorcentaje(x.Porcentaje02);
                x.Dto.PorcentajeCancelacionesCuota3Mas = ParsearPorcentaje(x.Porcentaje3Mas);
                
                if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
                {
                    x.Dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, null);
                    x.Dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(x.DescripcionJson, null);
                }
                
                return x.Dto;
            }).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones por Vendedor para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    private static IQueryable<AlertaCancelacionAsesor> ConstruirQueryCancelacionesVendedor(
        ReportesDbContext context,
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = context.AlertasCancelacionesAsesor.AsNoTracking().AsQueryable();

        // Aplicar filtros de fecha según el período seleccionado (DESDE/HASTA)
        // RB1: "Número de ventas" = total de ventas del vendedor en el período seleccionado
        if (fechaDesde.HasValue)
        {
            query = query.Where(x => x.FechaCarga >= fechaDesde.Value);
        }
        query = query.Where(x => x.FechaCarga <= fechaHasta);

        // Aplicar filtros de sponsors
        if (request.Sponsors != null && request.Sponsors.Count > 0)
        {
            var sponsorIds = request.Sponsors
                .Where(s => short.TryParse(s, out _))
                .Select(short.Parse)
                .ToList();
            if (sponsorIds.Count > 0)
            {
                query = query.Where(x => x.IdSponsor != null && sponsorIds.Contains(x.IdSponsor.Value));
            }
        }

        // Aplicar filtros de grupos de producto
        if (request.GruposProducto != null && request.GruposProducto.Count > 0)
        {
            var grupoIds = request.GruposProducto
                .Where(g => short.TryParse(g, out _))
                .Select(short.Parse)
                .ToList();
            if (grupoIds.Count > 0)
            {
                query = query.Where(x => x.IdGrupoProducto != null && grupoIds.Contains(x.IdGrupoProducto.Value));
            }
        }

        // Aplicar filtros de planes
        if (request.Planes != null && request.Planes.Count > 0)
        {
            var planIds = request.Planes
                .Where(p => int.TryParse(p, out _))
                .Select(int.Parse)
                .ToList();
            if (planIds.Count > 0)
            {
                query = query.Where(x => x.IdPlan != null && planIds.Contains(x.IdPlan.Value));
            }
        }

        // Aplicar filtros de vendedores
        if (request.Vendedores != null && request.Vendedores.Count > 0)
        {
            var vendedorIds = request.Vendedores
                .Where(v => short.TryParse(v, out _))
                .Select(short.Parse)
                .ToList();
            if (vendedorIds.Count > 0)
            {
                query = query.Where(x => x.IdVendedor != null && vendedorIds.Contains(x.IdVendedor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Count > 0)
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    query = query.Where(x => x.IdJson != null && EF.Functions.Like(x.IdJson, pattern));
                }
            }
        }

        return query;
    }

    private static IQueryable<JoinResultCancelacionesVendedor> ConstruirQueryBaseCancelacionesVendedor(
        ReportesDbContext context,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = from hecho in context.HechosContratos.AsNoTracking()
               join producto in context.DimProductos.AsNoTracking()
                   on hecho.IdProducto equals producto.IdProducto into productoGrp
               from pro in productoGrp.DefaultIfEmpty()
               join ejecutivo in context.DimEjecutivos.AsNoTracking()
                   on hecho.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGrp
               from eje in ejecutivoGrp.DefaultIfEmpty()
               join pago in context.MetricasPagos.AsNoTracking()
                   on hecho.IdClientePlanProducto equals pago.IdClientePlanProducto into pagoGrp
               from pag in pagoGrp.DefaultIfEmpty()
               where hecho.CmpFechaVenta <= fechaHasta
                  && eje.CedulaEjecutivo != null
               select new JoinResultCancelacionesVendedor { hecho = hecho, pro = pro, eje = eje, pag = pag };
        
        // Si FechaDesde viene, aplicar filtro adicional
        if (fechaDesde.HasValue)
        {
            query = query.Where(x => x.hecho.CmpFechaVenta >= fechaDesde.Value);
        }
        
        return query;
    }

    private static IQueryable<JoinResultCancelacionesVendedor> AplicarFiltrosCancelacionesVendedor(
        IQueryable<JoinResultCancelacionesVendedor> queryBase,
        ReporteAlertasCancelacionesVendedorConsultaRequest request)
    {
        queryBase = AplicarFiltroSponsorsCancelacionesVendedor(queryBase, request.Sponsors);
        queryBase = AplicarFiltrosDinamicosCancelacionesVendedor(queryBase, request.FiltrosDinamicos);
        return queryBase;
    }

    private static IQueryable<ReporteAlertasCancelacionesVendedorItemDto> AgruparYProyectarCancelacionesVendedor(
        IQueryable<JoinResultCancelacionesVendedor> queryBaseTyped)
    {
        var ventasAgrupadas = queryBaseTyped
            .GroupBy(x => new 
            { 
                GrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
                Producto = x.pro != null ? x.pro.Producto : null,
                Plan = x.pro != null ? x.pro.PlanProducto : null,
                IdentificacionVendedor = x.eje!.CedulaEjecutivo ?? string.Empty,
                NombreVendedor = x.eje!.EjecutivoSponsor ?? string.Empty,
                Sucursal = x.hecho.IdJson ?? string.Empty,
                DescripcionJson = x.hecho.DescripcionJson ?? string.Empty
            })
            .Select(g => new
            {
                g.Key.GrupoProducto,
                g.Key.Producto,
                g.Key.Plan,
                g.Key.IdentificacionVendedor,
                g.Key.NombreVendedor,
                g.Key.Sucursal,
                g.Key.DescripcionJson,
                NumVentas = g.Count(),
                Cancelaciones02 = g.Count(x => x.hecho.FechaCancelacion != null && 
                                               (x.pag!.CuotasCobradas == null || x.pag!.CuotasCobradas.Value <= 2)),
                Cancelaciones3Mas = g.Count(x => x.hecho.FechaCancelacion != null && 
                                                 x.pag!.CuotasCobradas != null && x.pag!.CuotasCobradas.Value >= 3)
            })
            .OrderByDescending(x => x.NumVentas);

        return ventasAgrupadas.Select(x => new ReporteAlertasCancelacionesVendedorItemDto
        {
            GrupoProducto = x.GrupoProducto,
            Producto = x.Producto,
            Plan = x.Plan,
            IdentificacionVendedor = x.IdentificacionVendedor,
            NombreVendedor = x.NombreVendedor,
            NumVentas = x.NumVentas,
            CancelacionesCuota02 = x.Cancelaciones02,
            PorcentajeCancelacionesCuota02 = CalcularPorcentaje(x.NumVentas, x.Cancelaciones02),
            CancelacionesCuota3Mas = x.Cancelaciones3Mas,
            PorcentajeCancelacionesCuota3Mas = CalcularPorcentaje(x.NumVentas, x.Cancelaciones3Mas)
        });
    }

    private static decimal CalcularPorcentaje(int total, int cantidad)
    {
        return total > 0 ? Math.Round((decimal)cantidad / total * 100, 2) : 0;
    }

    /// <summary>
    /// Parsea un porcentaje desde formato string (ej: "100.00%") a decimal
    /// </summary>
    private static decimal ParsearPorcentaje(string? porcentajeString)
    {
        if (string.IsNullOrWhiteSpace(porcentajeString))
            return 0;

        // Remover el símbolo % y espacios
        var limpio = porcentajeString.Trim().Replace("%", "").Trim();
        
        if (decimal.TryParse(limpio, out var resultado))
            return resultado;

        return 0;
    }

    #endregion

    #region Devoluciones

    public async Task<(List<ReporteAlertasDevolucionesItemDto> Datos, int TotalRegistros)> ConsultarDevolucionesAsync(
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var resultados = await ConstruirQueryDevoluciones(context, request, fechaDesde, fechaHasta, cancellationToken);
            
            var totalRegistros = resultados.Count;
            
            // Aplicar paginación
            var datos = resultados
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Devoluciones",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteAlertasDevolucionesItemDto>> ConsultarDevolucionesParaExportarAsync(
        ReporteAlertasDevolucionesExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            if (request.FechaHasta == null)
            {
                throw new ArgumentException(MensajeRequestCamposRequeridos, nameof(request));
            }

            var consultaRequest = new ReporteAlertasDevolucionesConsultaRequest(
                TipoReporte: request.TipoReporte,
                request.FechaHasta,
                request.FechaDesde,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var resultados = await ConstruirQueryDevoluciones(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Devoluciones para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    private static async Task<List<ReporteAlertasDevolucionesItemDto>> ConstruirQueryDevoluciones(
        ReportesDbContext context,
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        var queryBase = ConstruirQueryBaseDevoluciones(context, request, fechaDesde, fechaHasta);
        var datosAnonimos = await ProyectarQueryDevoluciones(queryBase, cancellationToken);
        return ProcesarResultadosDevoluciones(datosAnonimos);
    }

    private static IQueryable<AlertaDevolucion> ConstruirQueryBaseDevoluciones(
        ReportesDbContext context,
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = context.AlertasDevoluciones.AsNoTracking().AsQueryable();

        // Aplicar filtros de fecha basados en FECHA_CANCELACION
        // Nota: FECHA_ULTIMA_DEVOLUCION es un string con formato "2020-08-21 (2)", 
        // pero usamos FECHA_CANCELACION para filtrado de fechas
        query = AplicarFiltrosFechaDevoluciones(query, fechaDesde, fechaHasta);

        // Aplicar filtros de sponsors
        query = AplicarFiltroSponsorsDevoluciones(query, request.Sponsors);

        // Aplicar filtros de grupos de producto
        query = AplicarFiltroGruposProductoDevoluciones(query, request.GruposProducto);

        // Aplicar filtros de planes
        query = AplicarFiltroPlanesDevoluciones(query, request.Planes);

        // Aplicar filtros dinámicos de zonificación
        query = AplicarFiltrosDinamicosDevoluciones(query, request.FiltrosDinamicos);

        return query;
    }

    private static IQueryable<AlertaDevolucion> AplicarFiltrosFechaDevoluciones(
        IQueryable<AlertaDevolucion> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        if (fechaDesde.HasValue)
        {
            query = query.Where(x => x.FechaCancelacion != null && x.FechaCancelacion >= fechaDesde.Value);
        }

        query = query.Where(x => x.FechaCancelacion != null && x.FechaCancelacion <= fechaHasta);

        return query;
    }

    private static IQueryable<AlertaDevolucion> AplicarFiltroSponsorsDevoluciones(
        IQueryable<AlertaDevolucion> query,
        List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return query;

        var sponsorIds = sponsors
            .Where(s => short.TryParse(s, out _))
            .Select(short.Parse)
            .ToList();

        if (sponsorIds.Count == 0)
            return query;

        return query.Where(x => x.IdSponsor != null && sponsorIds.Contains(x.IdSponsor.Value));
    }

    private static IQueryable<AlertaDevolucion> AplicarFiltroGruposProductoDevoluciones(
        IQueryable<AlertaDevolucion> query,
        List<string>? gruposProducto)
    {
        if (gruposProducto == null || gruposProducto.Count == 0)
            return query;

        var grupoIds = gruposProducto
            .Where(g => short.TryParse(g, out _))
            .Select(short.Parse)
            .ToList();

        if (grupoIds.Count == 0)
            return query;

        return query.Where(x => x.IdGrupoProducto != null && grupoIds.Contains(x.IdGrupoProducto.Value));
    }

    private static IQueryable<AlertaDevolucion> AplicarFiltroPlanesDevoluciones(
        IQueryable<AlertaDevolucion> query,
        List<string>? planes)
    {
        if (planes == null || planes.Count == 0)
            return query;

        var planIds = planes
            .Where(p => int.TryParse(p, out _))
            .Select(int.Parse)
            .ToList();

        if (planIds.Count == 0)
            return query;

        return query.Where(x => x.IdPlan != null && planIds.Contains(x.IdPlan.Value));
    }

    private static IQueryable<AlertaDevolucion> AplicarFiltrosDinamicosDevoluciones(
        IQueryable<AlertaDevolucion> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                var patternValue = pattern; // Capturar en variable local
                query = query.Where(x => x.IdJson != null && EF.Functions.Like(x.IdJson, patternValue));
            }
        }

        return query;
    }

    private static async Task<List<DevolucionProyeccion>> ProyectarQueryDevoluciones(
        IQueryable<AlertaDevolucion> queryBaseTyped,
        CancellationToken cancellationToken)
    {
        return await queryBaseTyped
            .Select(x => new DevolucionProyeccion
            {
                IdentificacionTitular = x.IdentificacionTitular,
                NombreTitular = x.NombreTitular,
                ValoresDevueltos = x.ValoresDevueltos ?? 0m,
                Estado = x.Estado,
                FechaCancelacion = x.FechaCancelacion,
                IdentificacionVendedor = x.IdentificacionVendedor,
                NombreVendedor = x.NombreVendedor,
                DescripcionJson = x.DescripcionJson,
                FechaUltimaDevolucion = x.FechaUltimaDevolucion
            })
            .ToListAsync(cancellationToken);
    }

    private static List<ReporteAlertasDevolucionesItemDto> ProcesarResultadosDevoluciones(List<DevolucionProyeccion> datosAnonimos)
    {
        return datosAnonimos
            .Select(x => CrearDtoDevolucion(x))
            .OrderByDescending(x => ExtraerFechaUltimaDevolucionParaOrdenar(x.FechaUltimaDevolucion))
            .ToList();
    }

    private static ReporteAlertasDevolucionesItemDto CrearDtoDevolucion(DevolucionProyeccion x)
    {
        var dto = new ReporteAlertasDevolucionesItemDto
        {
            IdentificacionTitular = x.IdentificacionTitular,
            NombreTitular = x.NombreTitular,
            ValoresDevueltos = x.ValoresDevueltos,
            Estado = x.Estado,
            FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
            IdentificacionVendedor = x.IdentificacionVendedor,
            NombreVendedor = x.NombreVendedor,
            FechaUltimaDevolucion = x.FechaUltimaDevolucion // Mantener como string ya que viene en formato "2020-08-21 (2)"
        };

        if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
        {
            dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, null);
            dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(x.DescripcionJson, null);
        }

        return dto;
    }

    /// <summary>
    /// Extrae la fecha de FECHA_ULTIMA_DEVOLUCION para ordenamiento
    /// Formato esperado: "2020-08-21 (2)" o "2024-12-20 (1); 2025-01-06 (2)"
    /// </summary>
    private static DateTime? ExtraerFechaUltimaDevolucionParaOrdenar(string? fechaUltimaDevolucion)
    {
        if (string.IsNullOrWhiteSpace(fechaUltimaDevolucion))
            return null;

        // Si contiene ";", tomar la primera fecha (mas reciente)
        var fechaParte = ExtraerPrimeraFechaDeString(fechaUltimaDevolucion);
        if (string.IsNullOrWhiteSpace(fechaParte))
            return null;

        // Extraer la parte de la fecha antes del "("
        var fechaString = ExtraerFechaAntesDeParentesis(fechaParte);
        if (string.IsNullOrWhiteSpace(fechaString))
            return null;

        // Intentar parsear como fecha
        return DateTime.TryParse(fechaString, out var fecha) ? fecha : null;
    }

    private static string? ExtraerPrimeraFechaDeString(string fechaUltimaDevolucion)
    {
        return fechaUltimaDevolucion.Split(';').FirstOrDefault()?.Trim();
    }

    private static string? ExtraerFechaAntesDeParentesis(string fechaParte)
    {
        return fechaParte.Split('(').FirstOrDefault()?.Trim();
    }

    #endregion

    #region Métodos auxiliares para aplicar filtros

    /// <summary>
    /// Aplica filtro de sponsors a una query base de reventas
    /// </summary>

    /// <summary>
    /// Aplica filtro de sponsors a una query base de cancelaciones cuota 01
    /// </summary>
    private static IQueryable<JoinResultCancelacionesCuota01> AplicarFiltroSponsorsCancelacionesCuota01(
        IQueryable<JoinResultCancelacionesCuota01> queryBase,
        List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return queryBase;

        var sponsorIds = sponsors
            .Where(s => int.TryParse(s, out _))
            .Select(int.Parse)
            .ToList();

        if (sponsorIds.Count == 0)
            return queryBase;

        return queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
    }

    /// <summary>
    /// Aplica filtros dinámicos de zonificación (ID_JSON) a una query base de cancelaciones cuota 01
    /// </summary>
    private static IQueryable<JoinResultCancelacionesCuota01> AplicarFiltrosDinamicosCancelacionesCuota01(
        IQueryable<JoinResultCancelacionesCuota01> queryBase,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return queryBase;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                var patternValue = pattern; // Capturar en variable local
                queryBase = queryBase.Where(x => x.hecho.IdJson != null && EF.Functions.Like(x.hecho.IdJson, patternValue));
            }
        }

        return queryBase;
    }

    /// <summary>
    /// Aplica filtro de sponsors a una query base de cancelaciones vendedor
    /// </summary>
    private static IQueryable<JoinResultCancelacionesVendedor> AplicarFiltroSponsorsCancelacionesVendedor(
        IQueryable<JoinResultCancelacionesVendedor> queryBase,
        List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return queryBase;

        var sponsorIds = sponsors
            .Where(s => int.TryParse(s, out _))
            .Select(int.Parse)
            .ToList();

        if (sponsorIds.Count == 0)
            return queryBase;

        return queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
    }

    /// <summary>
    /// Aplica filtros dinámicos de zonificación (ID_JSON) a una query base de cancelaciones vendedor
    /// </summary>
    private static IQueryable<JoinResultCancelacionesVendedor> AplicarFiltrosDinamicosCancelacionesVendedor(
        IQueryable<JoinResultCancelacionesVendedor> queryBase,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return queryBase;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                var patternValue = pattern; // Capturar en variable local
                queryBase = queryBase.Where(x => x.hecho.IdJson != null && EF.Functions.Like(x.hecho.IdJson, patternValue));
            }
        }

        return queryBase;
    }


    #endregion
}

