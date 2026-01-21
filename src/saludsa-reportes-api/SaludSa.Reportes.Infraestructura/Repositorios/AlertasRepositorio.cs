using AutoMapper;
using Microsoft.EntityFrameworkCore;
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
    /// Tipo interno que representa el resultado del join para reventas
    /// </summary>
    private sealed class JoinResultReventas
    {
        public HechoContrato hecho { get; set; } = null!;
        public DimCliente? cli { get; set; }
        public DimProducto? pro { get; set; }
        public DimEjecutivo? eje { get; set; }
        public MetricaPago? pag { get; set; }
        public HechoContrato? prev { get; set; }
    }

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
    /// Tipo interno que representa el resultado del join para devoluciones
    /// </summary>
    private sealed class JoinResultDevoluciones
    {
        public HechoContrato hecho { get; set; } = null!;
        public DimCliente? cli { get; set; }
        public DimEjecutivo? eje { get; set; }
        public MetricaDevolucion? dev { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de devoluciones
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
        public DateTime? FechaUltimaDevolucion { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de reventas - Paso 1: propiedades básicas
    /// </summary>
    private sealed class ReventasProyeccionPaso1
    {
        public int? IdClientePlanProducto { get; set; }
        public DateTime? CmpFechaVenta { get; set; }
        public string? Estado { get; set; }
        public string? IdJson { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public DimProducto? Pro { get; set; }
        public DimCliente? Cli { get; set; }
        public MetricaPago? Pag { get; set; }
        public DimEjecutivo? Eje { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de reventas - Paso 2: extraer propiedades de entidades
    /// </summary>
    private sealed class ReventasProyeccionPaso2
    {
        public int? IdClientePlanProducto { get; set; }
        public DateTime? CmpFechaVenta { get; set; }
        public string? Estado { get; set; }
        public string? IdJson { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? GrupoProducto { get; set; }
        public string? Producto { get; set; }
        public string? Plan { get; set; }
        public string? Identificacion { get; set; }
        public string? NombresApellidos { get; set; }
        public string? Ciudad { get; set; }
        public decimal CuotasCobradas { get; set; }
        public string? CedulaEjecutivo { get; set; }
        public string? EjecutivoSponsor { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de reventas - Paso 3: propiedades finales
    /// </summary>
    private sealed class ReventasProyeccionIntermedia
    {
        public int? IdClientePlanProducto { get; set; }
        public DateTime? CmpFechaVenta { get; set; }
        public string? Estado { get; set; }
        public string? IdJson { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? GrupoProducto { get; set; }
        public string? Producto { get; set; }
        public string? Plan { get; set; }
        public string? Identificacion { get; set; }
        public string? NombresApellidos { get; set; }
        public string? Ciudad { get; set; }
        public decimal CuotasCobradas { get; set; }
        public string? CedulaEjecutivo { get; set; }
        public string? EjecutivoSponsor { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de cancelaciones cuota 01 - Paso 1: propiedades básicas
    /// </summary>
    private sealed class CancelacionesCuota01ProyeccionPaso1
    {
        public DateTime? FechaVenta { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? Estado { get; set; }
        public DimProducto? Pro { get; set; }
        public DimCliente? Cli { get; set; }
        public MetricaPago? Pag { get; set; }
        public DimEjecutivo? Eje { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de cancelaciones cuota 01 - Paso 2: extraer propiedades de entidades
    /// </summary>
    private sealed class CancelacionesCuota01ProyeccionPaso2
    {
        public DateTime? FechaVenta { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? Estado { get; set; }
        public string? GrupoProducto { get; set; }
        public string? Producto { get; set; }
        public string? Plan { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public string? DireccionInmueble { get; set; }
        public decimal CuotasCobradas { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de cancelaciones cuota 01 - Paso 3: propiedades finales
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

            var query = ConstruirQueryReventas(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await query.CountAsync(cancellationToken);
            
            // El ordenamiento ya está aplicado en ConstruirQueryReventas, solo aplicar paginación
            var datos = await query
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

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

            var query = ConstruirQueryReventas(context, consultaRequest, fechaDesde, fechaHasta);
            
            // El ordenamiento ya está aplicado en ConstruirQueryReventas
            return await query.ToListAsync(cancellationToken);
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

    private static IQueryable<ReporteAlertasReventasItemDto> ConstruirQueryReventas(
        ReportesDbContext context,
        ReporteAlertasReventasConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var queryBase = ConstruirQueryBaseReventas(context, fechaDesde, fechaHasta);
        queryBase = AplicarFiltrosReventas(queryBase, request);
        return ProyectarYOrdenarReventas(queryBase);
    }

    private static IQueryable<JoinResultReventas> ConstruirQueryBaseReventas(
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
               join previo in context.HechosContratos.AsNoTracking()
                   on hecho.IdCliente equals previo.IdCliente into previoGrp
               from prev in previoGrp.DefaultIfEmpty()
               where hecho.CmpFechaVenta <= fechaHasta
                  && prev.IdClientePlanProducto != null
                  && prev.FechaCancelacion != null
                  && prev.FechaCancelacion < hecho.CmpFechaVenta
                  && hecho.IdClientePlanProducto != null
                  && prev.IdClientePlanProducto!.Value != hecho.IdClientePlanProducto!.Value
               select new JoinResultReventas { hecho = hecho, cli = cli, pro = pro, eje = eje, pag = pag, prev = prev };
        
        // Si FechaDesde viene, aplicar filtro adicional
        if (fechaDesde.HasValue)
        {
            query = query.Where(x => x.hecho.CmpFechaVenta >= fechaDesde.Value);
        }
        
        return query;
    }

    private static IQueryable<JoinResultReventas> AplicarFiltrosReventas(
        IQueryable<JoinResultReventas> queryBase,
        ReporteAlertasReventasConsultaRequest request)
    {
        queryBase = AplicarFiltroSponsorsReventas(queryBase, request.Sponsors);
        queryBase = AplicarFiltrosDinamicosReventas(queryBase, request.FiltrosDinamicos);
        return queryBase;
    }

    private static IQueryable<ReporteAlertasReventasItemDto> ProyectarYOrdenarReventas(IQueryable<JoinResultReventas> queryBaseTyped)
    {
        var queryIntermedia = ProyectarReventasIntermedia(queryBaseTyped);
        var queryOrdenada = queryIntermedia
            .Distinct()
            .OrderByDescending(x => x.CmpFechaVenta);

        return ProyectarReventasFinal(queryOrdenada);
    }

    private static IQueryable<ReventasProyeccionIntermedia> ProyectarReventasIntermedia(IQueryable<JoinResultReventas> queryBaseTyped)
    {
        var paso1 = queryBaseTyped.Select(x => new ReventasProyeccionPaso1
        {
            IdClientePlanProducto = x.hecho.IdClientePlanProducto,
            CmpFechaVenta = x.hecho.CmpFechaVenta,
            Estado = x.hecho.Estado,
            IdJson = x.hecho.IdJson,
            FechaCancelacion = x.prev != null ? x.prev.FechaCancelacion : null,
            Pro = x.pro,
            Cli = x.cli,
            Pag = x.pag,
            Eje = x.eje
        });

        var paso2 = paso1.Select(x => new ReventasProyeccionPaso2
        {
            IdClientePlanProducto = x.IdClientePlanProducto,
            CmpFechaVenta = x.CmpFechaVenta,
            Estado = x.Estado,
            IdJson = x.IdJson,
            FechaCancelacion = x.FechaCancelacion,
            GrupoProducto = x.Pro != null ? x.Pro.CmpNombreGrupoProducto : null,
            Producto = x.Pro != null ? x.Pro.Producto : null,
            Plan = x.Pro != null ? x.Pro.PlanProducto : null,
            Identificacion = x.Cli != null ? x.Cli.Identificacion : null,
            NombresApellidos = x.Cli != null ? x.Cli.NombresApellidos : null,
            Ciudad = x.Cli != null ? x.Cli.Ciudad : null,
            CuotasCobradas = (decimal)(x.Pag!.CuotasCobradas ?? 0),
            CedulaEjecutivo = x.Eje != null ? x.Eje.CedulaEjecutivo : null,
            EjecutivoSponsor = x.Eje != null ? x.Eje.EjecutivoSponsor : null
        });

        return paso2.Select(x => new ReventasProyeccionIntermedia
        {
            IdClientePlanProducto = x.IdClientePlanProducto,
            CmpFechaVenta = x.CmpFechaVenta,
            Estado = x.Estado,
            IdJson = x.IdJson,
            FechaCancelacion = x.FechaCancelacion,
            GrupoProducto = x.GrupoProducto,
            Producto = x.Producto,
            Plan = x.Plan,
            Identificacion = x.Identificacion,
            NombresApellidos = x.NombresApellidos,
            Ciudad = x.Ciudad,
            CuotasCobradas = x.CuotasCobradas,
            CedulaEjecutivo = x.CedulaEjecutivo,
            EjecutivoSponsor = x.EjecutivoSponsor
        });
    }

    // Métodos auxiliares mantenidos para uso fuera de LINQ (si se necesitan)
    private static DateTime? ObtenerFechaCancelacionPrevia(HechoContrato? prev) => prev?.FechaCancelacion;
    private static string? ObtenerGrupoProducto(DimProducto? pro) => pro?.CmpNombreGrupoProducto;
    private static string? ObtenerProducto(DimProducto? pro) => pro?.Producto;
    private static string? ObtenerPlan(DimProducto? pro) => pro?.PlanProducto;
    private static string? ObtenerIdentificacionCliente(DimCliente? cli) => cli?.Identificacion;
    private static string? ObtenerNombresApellidosCliente(DimCliente? cli) => cli?.NombresApellidos;
    private static string? ObtenerCiudadCliente(DimCliente? cli) => cli?.Ciudad;
    private static string? ObtenerCedulaEjecutivo(DimEjecutivo? eje) => eje?.CedulaEjecutivo;
    private static string? ObtenerEjecutivoSponsor(DimEjecutivo? eje) => eje?.EjecutivoSponsor;

    private static IQueryable<ReporteAlertasReventasItemDto> ProyectarReventasFinal(IQueryable<ReventasProyeccionIntermedia> queryIntermedia)
    {
        return queryIntermedia.Select(x => new ReporteAlertasReventasItemDto
        {
            GrupoProducto = x.GrupoProducto,
            Producto = x.Producto,
            Plan = x.Plan,
            IdentificacionTitular = x.Identificacion,
            NombreTitular = x.NombresApellidos,
            DireccionInmueble = x.Ciudad,
            FechaVenta = FormatearFecha(x.CmpFechaVenta),
            FechaCancelacion = FormatearFecha(x.FechaCancelacion),
            CuotasCobradas = (int)x.CuotasCobradas,
            IdentificacionVendedor = x.CedulaEjecutivo,
            NombreVendedor = x.EjecutivoSponsor,
            Estado = x.Estado
        });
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

            var query = ConstruirQueryCancelacionesCuota01(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await query.CountAsync(cancellationToken);
            
            // El ordenamiento ya está aplicado en ConstruirQueryCancelacionesCuota01, solo aplicar paginación
            var datos = await query
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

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

            var query = ConstruirQueryCancelacionesCuota01(context, consultaRequest, fechaDesde, fechaHasta);
            
            // El ordenamiento ya está aplicado en ConstruirQueryCancelacionesCuota01
            return await query.ToListAsync(cancellationToken);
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

    private static IQueryable<ReporteAlertasCancelacionesCuota01ItemDto> ConstruirQueryCancelacionesCuota01(
        ReportesDbContext context,
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var queryBase = ConstruirQueryBaseCancelacionesCuota01(context, fechaDesde, fechaHasta);
        queryBase = AplicarFiltrosCancelacionesCuota01(queryBase, request);
        return ProyectarYOrdenarCancelacionesCuota01(queryBase);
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

    private static IQueryable<CancelacionesCuota01ProyeccionIntermedia> ProyectarCancelacionesCuota01Intermedia(IQueryable<JoinResultCancelacionesCuota01> queryBaseTyped)
    {
        var paso1 = queryBaseTyped.Select(x => new CancelacionesCuota01ProyeccionPaso1
        {
            FechaVenta = x.hecho.CmpFechaVenta,
            FechaCancelacion = x.hecho.FechaCancelacion,
            Estado = x.hecho.Estado,
            Pro = x.pro,
            Cli = x.cli,
            Pag = x.pag,
            Eje = x.eje
        });

        var paso2 = paso1.Select(x => new CancelacionesCuota01ProyeccionPaso2
        {
            FechaVenta = x.FechaVenta,
            FechaCancelacion = x.FechaCancelacion,
            Estado = x.Estado,
            GrupoProducto = x.Pro != null ? x.Pro.CmpNombreGrupoProducto : null,
            Producto = x.Pro != null ? x.Pro.Producto : null,
            Plan = x.Pro != null ? x.Pro.PlanProducto : null,
            IdentificacionTitular = x.Cli != null ? x.Cli.Identificacion : null,
            NombreTitular = x.Cli != null ? x.Cli.NombresApellidos : null,
            DireccionInmueble = x.Cli != null ? x.Cli.Ciudad : null,
            CuotasCobradas = (decimal)(x.Pag!.CuotasCobradas ?? 0),
            IdentificacionVendedor = x.Eje != null ? x.Eje.CedulaEjecutivo : null,
            NombreVendedor = x.Eje != null ? x.Eje.EjecutivoSponsor : null
        });

        return paso2.Select(x => new CancelacionesCuota01ProyeccionIntermedia
        {
            GrupoProducto = x.GrupoProducto,
            Producto = x.Producto,
            Plan = x.Plan,
            IdentificacionTitular = x.IdentificacionTitular,
            NombreTitular = x.NombreTitular,
            DireccionInmueble = x.DireccionInmueble,
            FechaVenta = x.FechaVenta,
            FechaCancelacion = x.FechaCancelacion,
            CuotasCobradas = x.CuotasCobradas,
            IdentificacionVendedor = x.IdentificacionVendedor,
            NombreVendedor = x.NombreVendedor,
            Estado = x.Estado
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

            var query = ConstruirQueryCancelacionesVendedor(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await query.CountAsync(cancellationToken);
            
            // El ordenamiento ya está aplicado en ConstruirQueryCancelacionesVendedor, solo aplicar paginación
            var datos = await query
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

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

            var query = ConstruirQueryCancelacionesVendedor(context, consultaRequest, fechaDesde, fechaHasta);
            
            // El ordenamiento ya está aplicado en ConstruirQueryCancelacionesVendedor
            return await query.ToListAsync(cancellationToken);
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

    private static IQueryable<ReporteAlertasCancelacionesVendedorItemDto> ConstruirQueryCancelacionesVendedor(
        ReportesDbContext context,
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var queryBase = ConstruirQueryBaseCancelacionesVendedor(context, fechaDesde, fechaHasta);
        queryBase = AplicarFiltrosCancelacionesVendedor(queryBase, request);
        return AgruparYProyectarCancelacionesVendedor(queryBase);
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
                Sucursal = x.hecho.IdJson ?? string.Empty
            })
            .Select(g => new
            {
                g.Key.GrupoProducto,
                g.Key.Producto,
                g.Key.Plan,
                g.Key.IdentificacionVendedor,
                g.Key.NombreVendedor,
                g.Key.Sucursal,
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
        var queryBase = ConstruirQueryBaseDevoluciones(context, fechaDesde, fechaHasta);
        queryBase = AplicarFiltrosDevoluciones(queryBase, request);
        var datosAnonimos = await ProyectarQueryDevoluciones(queryBase, cancellationToken);
        return ProcesarResultadosDevoluciones(datosAnonimos);
    }

    private static IQueryable<JoinResultDevoluciones> ConstruirQueryBaseDevoluciones(
        ReportesDbContext context,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = from hecho in context.HechosContratos.AsNoTracking()
               join cliente in context.DimClientes.AsNoTracking()
                   on hecho.IdCliente equals cliente.IdCliente into clienteGrp
               from cli in clienteGrp.DefaultIfEmpty()
               join ejecutivo in context.DimEjecutivos.AsNoTracking()
                   on hecho.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGrp
               from eje in ejecutivoGrp.DefaultIfEmpty()
               join devolucion in context.MetricasDevolucion.AsNoTracking()
                   on hecho.IdClientePlanProducto equals devolucion.IdClientePlanProducto into devolucionGrp
               from dev in devolucionGrp.DefaultIfEmpty()
               where dev.ValoresDevueltos != null
                  && dev.ValoresDevueltos > 0
                  && dev.UltimaFechaDevolucion != null
                  && dev.UltimaFechaDevolucion <= fechaHasta
               select new JoinResultDevoluciones { hecho = hecho, cli = cli, eje = eje, dev = dev };
        
        // Si FechaDesde viene, aplicar filtro adicional
        if (fechaDesde.HasValue)
        {
            var fechaDesdeValue = fechaDesde.Value;
            query = query.Where(x => x.dev!.UltimaFechaDevolucion != null && x.dev.UltimaFechaDevolucion >= fechaDesdeValue);
        }
        
        return query;
    }

    private static IQueryable<JoinResultDevoluciones> AplicarFiltrosDevoluciones(
        IQueryable<JoinResultDevoluciones> queryBase,
        ReporteAlertasDevolucionesConsultaRequest request)
    {
        queryBase = AplicarFiltroSponsorsDevoluciones(queryBase, request.Sponsors);
        queryBase = AplicarFiltrosDinamicosDevoluciones(queryBase, request.FiltrosDinamicos);
        return queryBase;
    }

    private static async Task<List<DevolucionProyeccion>> ProyectarQueryDevoluciones(
        IQueryable<JoinResultDevoluciones> queryBaseTyped,
        CancellationToken cancellationToken)
    {
        return await queryBaseTyped
            .Select(x => new DevolucionProyeccion
            {
                IdentificacionTitular = x.cli != null ? x.cli.Identificacion : null,
                NombreTitular = x.cli != null ? x.cli.NombresApellidos : null,
                ValoresDevueltos = x.dev!.ValoresDevueltos != null ? x.dev!.ValoresDevueltos.Value : 0m,
                Estado = x.hecho.Estado,
                FechaCancelacion = x.hecho.FechaCancelacion,
                IdentificacionVendedor = x.eje!.CedulaEjecutivo,
                NombreVendedor = x.eje!.EjecutivoSponsor,
                DescripcionJson = x.hecho.DescripcionJson,
                FechaUltimaDevolucion = x.dev!.UltimaFechaDevolucion
            })
            .ToListAsync(cancellationToken);
    }

    private static List<ReporteAlertasDevolucionesItemDto> ProcesarResultadosDevoluciones(List<DevolucionProyeccion> datosAnonimos)
    {
        return datosAnonimos
            .Select(x => CrearDtoDevolucion(x))
            .OrderByDescending(x => x.FechaUltimaDevolucion)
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
            FechaUltimaDevolucion = x.FechaUltimaDevolucion.HasValue ? Formato.DateTimeToString(x.FechaUltimaDevolucion.Value) : null
        };

        if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
        {
            dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, null);
        }

        return dto;
    }

    #endregion

    #region Métodos auxiliares para aplicar filtros

    /// <summary>
    /// Aplica filtro de sponsors a una query base de reventas
    /// </summary>
    private static IQueryable<JoinResultReventas> AplicarFiltroSponsorsReventas(
        IQueryable<JoinResultReventas> queryBase,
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
    /// Aplica filtros dinámicos de zonificación (ID_JSON) a una query base de reventas
    /// </summary>
    private static IQueryable<JoinResultReventas> AplicarFiltrosDinamicosReventas(
        IQueryable<JoinResultReventas> queryBase,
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

    /// <summary>
    /// Aplica filtro de sponsors a una query base de devoluciones
    /// </summary>
    private static IQueryable<JoinResultDevoluciones> AplicarFiltroSponsorsDevoluciones(
        IQueryable<JoinResultDevoluciones> queryBase,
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
    /// Aplica filtros dinámicos de zonificación (ID_JSON) a una query base de devoluciones
    /// </summary>
    private static IQueryable<JoinResultDevoluciones> AplicarFiltrosDinamicosDevoluciones(
        IQueryable<JoinResultDevoluciones> queryBase,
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

