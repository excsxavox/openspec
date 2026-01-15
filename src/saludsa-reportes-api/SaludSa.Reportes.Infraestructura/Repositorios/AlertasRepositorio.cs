using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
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
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    public AlertasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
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
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    #endregion

    #region Re-ventas

    public async Task<(List<ReporteAlertasReventasItemDto> Datos, int TotalRegistros)> ConsultarReventasAsync(
        ReporteAlertasReventasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var resultados = await ConstruirQueryReventas(context, request, fechaDesde, fechaHasta, cancellationToken);
            
            var totalRegistros = resultados.Count;
            
            // El ordenamiento ya está aplicado en ConstruirQueryReventas, solo aplicar paginación
            var datos = await query
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Re-ventas",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteAlertasReventasItemDto>> ConsultarReventasParaExportarAsync(
        ReporteAlertasReventasExportarRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var consultaRequest = new ReporteAlertasReventasConsultaRequest(
                request.FechaDesde,
                request.FechaHasta,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var resultados = await ConstruirQueryReventas(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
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
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    private async Task<List<ReporteAlertasReventasItemDto>> ConstruirQueryReventas(
        ReportesDbContext context,
        ReporteAlertasReventasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        // Subconsulta: contratos que tienen una venta anterior cancelada del mismo cliente
        // RB1: Coincidencia por Identificación Cliente
        // RB2: Debe existir Fecha Venta y Fecha Cancelación de una venta previa
        // RB3: Debe existir una nueva venta del mismo cliente después de cancelación
        // Query base con objeto anónimo para aplicar filtros antes de proyectar
        var queryBase = from hecho in context.HechosContratos.AsNoTracking()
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
                    
                    // Buscar si existe un contrato previo cancelado del mismo cliente
                    join previo in context.HechosContratos.AsNoTracking()
                        on hecho.IdCliente equals previo.IdCliente into previoGrp
                    from prev in previoGrp.DefaultIfEmpty()
                    
                    where hecho.CmpFechaVenta >= fechaDesde
                       && hecho.CmpFechaVenta <= fechaHasta
                       && prev.FechaCancelacion != null
                       && prev.FechaCancelacion < hecho.CmpFechaVenta
                       && prev.IdClientePlanProducto != null
                       && prev.IdClientePlanProducto != hecho.IdClientePlanProducto
                    
                    select new { hecho, cli, pro, eje, pag, prev };

        // Aplicar filtros de Sponsors ANTES de proyectar
        if (request.Sponsors != null && request.Sponsors.Any())
        {
            var sponsorIds = request.Sponsors
                .Where(s => int.TryParse(s, out _))
                .Select(int.Parse)
                .ToList();

            if (sponsorIds.Any())
            {
                queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación (ID_JSON) ANTES de proyectar
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    queryBase = queryBase.Where(x => x.hecho.IdJson != null && EF.Functions.Like(x.hecho.IdJson, pattern));
                }
            }
        }

        // Hacer Distinct sobre un objeto anónimo con propiedades clave antes de proyectar
        // Esto evita problemas con Distinct() en proyecciones que contienen métodos
        var queryDistinct = queryBase
            .Select(x => new
            {
                x.hecho.IdClientePlanProducto,
                x.hecho.CmpFechaVenta,
                x.hecho.Estado,
                x.hecho.IdJson,
                x.prev.FechaCancelacion,
                GrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
                Producto = x.pro != null ? x.pro.Producto : null,
                Plan = x.pro != null ? x.pro.PlanProducto : null,
                Identificacion = x.cli != null ? x.cli.Identificacion : null,
                NombresApellidos = x.cli != null ? x.cli.NombresApellidos : null,
                Ciudad = x.cli != null ? x.cli.Ciudad : null,
                CuotasCobradas = x.pag.CuotasCobradas ?? 0,
                CedulaEjecutivo = x.eje != null ? x.eje.CedulaEjecutivo : null,
                EjecutivoSponsor = x.eje != null ? x.eje.EjecutivoSponsor : null
            })
            .Distinct();

        // Ordenar por fecha antes de proyectar (EF puede traducir esto a SQL)
        var queryOrdenada = queryDistinct
            .OrderByDescending(x => x.CmpFechaVenta);

        // Ahora proyectar al DTO con el formato correcto
        var query = queryOrdenada.Select(x => new ReporteAlertasReventasItemDto(
                        x.GrupoProducto,
                        x.Producto,
                        x.Plan,
                        x.Identificacion,
                        x.NombresApellidos,
                        x.Ciudad,
                        x.CmpFechaVenta.HasValue ? Formato.DateTimeToString(x.CmpFechaVenta.Value) : null,
                        x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                        (int)x.CuotasCobradas,
                        x.CedulaEjecutivo,
                        x.EjecutivoSponsor,
                        x.IdJson,
                        x.Estado
                    ));

        return query;
    }

            return dto;
        }).ToList();

        return resultados;
    }

    #endregion

    #region Cancelaciones Cuota 0 y 1

    public async Task<(List<ReporteAlertasCancelacionesCuota01ItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesCuota01Async(
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var resultados = await ConstruirQueryCancelacionesCuota01(context, request, fechaDesde, fechaHasta, cancellationToken);
            
            var totalRegistros = resultados.Count;
            
            // El ordenamiento ya está aplicado en ConstruirQueryCancelacionesCuota01, solo aplicar paginación
            var datos = await query
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones Cuota 0-1",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteAlertasCancelacionesCuota01ItemDto>> ConsultarCancelacionesCuota01ParaExportarAsync(
        ReporteAlertasCancelacionesCuota01ExportarRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var consultaRequest = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
                request.FechaDesde,
                request.FechaHasta,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var resultados = await ConstruirQueryCancelacionesCuota01(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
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
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    private async Task<List<ReporteAlertasCancelacionesCuota01ItemDto>> ConstruirQueryCancelacionesCuota01(
        ReportesDbContext context,
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        // RB1: Incluir planes cancelados con Nº Cuotas cobradas = 0 o 1
        // Query base con objeto anónimo para aplicar filtros antes de proyectar
        var queryBase = from hecho in context.HechosContratos.AsNoTracking()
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
                    
                    where hecho.FechaCancelacion >= fechaDesde
                       && hecho.FechaCancelacion <= fechaHasta
                       && hecho.FechaCancelacion != null
                       && (pag.CuotasCobradas == null || pag.CuotasCobradas == 0 || pag.CuotasCobradas == 1)
                    
                    select new { hecho, cli, pro, eje, pag };

        // Aplicar filtros de Sponsors ANTES de proyectar
        if (request.Sponsors != null && request.Sponsors.Any())
        {
            var sponsorIds = request.Sponsors
                .Where(s => int.TryParse(s, out _))
                .Select(int.Parse)
                .ToList();

            if (sponsorIds.Any())
            {
                queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación (ID_JSON) ANTES de proyectar
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    queryBase = queryBase.Where(x => x.hecho.IdJson != null && EF.Functions.Like(x.hecho.IdJson, pattern));
                }
            }
        }

        // Ordenar por fecha de cancelación antes de proyectar (EF puede traducir esto a SQL)
        var queryOrdenada = queryBase
            .OrderByDescending(x => x.hecho.FechaCancelacion);

        // Ahora proyectar al DTO
        var query = queryOrdenada.Select(x => new ReporteAlertasCancelacionesCuota01ItemDto(
                        x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
                        x.pro != null ? x.pro.Producto : null,
                        x.pro != null ? x.pro.PlanProducto : null,
                        x.cli != null ? x.cli.Identificacion : null,
                        x.cli != null ? x.cli.NombresApellidos : null,
                        x.cli != null ? x.cli.Ciudad : null, // Usamos Ciudad en lugar de Direccion
                        x.hecho.CmpFechaVenta.HasValue ? Formato.DateTimeToString(x.hecho.CmpFechaVenta.Value) : null,
                        x.hecho.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.hecho.FechaCancelacion.Value) : null,
                        (int)(x.pag.CuotasCobradas ?? 0), // No comparar entidad keyless, usar propiedad directamente
                        x.eje != null ? x.eje.CedulaEjecutivo : null,
                        x.eje != null ? x.eje.EjecutivoSponsor : null,
                        x.hecho.IdJson,
                        x.hecho.Estado
                    ));

        return resultados;
    }

    #endregion

    #region Cancelaciones por Vendedor

    public async Task<(List<ReporteAlertasCancelacionesVendedorItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesVendedorAsync(
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var resultados = await ConstruirQueryCancelacionesVendedor(context, request, fechaDesde, fechaHasta, cancellationToken);
            
            var totalRegistros = resultados.Count;
            
            // El ordenamiento ya está aplicado en ConstruirQueryCancelacionesVendedor, solo aplicar paginación
            var datos = await query
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones por Vendedor",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteAlertasCancelacionesVendedorItemDto>> ConsultarCancelacionesVendedorParaExportarAsync(
        ReporteAlertasCancelacionesVendedorExportarRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var consultaRequest = new ReporteAlertasCancelacionesVendedorConsultaRequest(
                request.FechaDesde,
                request.FechaHasta,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes,
                request.Vendedores)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var resultados = await ConstruirQueryCancelacionesVendedor(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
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
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    private async Task<List<ReporteAlertasCancelacionesVendedorItemDto>> ConstruirQueryCancelacionesVendedor(
        ReportesDbContext context,
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        // Agrupa por vendedor y calcula las métricas
        // RB1: "Número de ventas" = total de ventas del vendedor en el período seleccionado
        // RB2: "Planes cancelados 0–2 cuotas" = cancelaciones con cuotas pagadas 0 a 2
        // RB4: % CANCELACIONES = (Cancelados / Ventas) * 100
        // Query base con objeto anónimo para aplicar filtros antes de agrupar
        var queryBase = from hecho in context.HechosContratos.AsNoTracking()
                                 join producto in context.DimProductos.AsNoTracking()
                                     on hecho.IdProducto equals producto.IdProducto into productoGrp
                                 from pro in productoGrp.DefaultIfEmpty()
                                 
                                 join ejecutivo in context.DimEjecutivos.AsNoTracking()
                                     on hecho.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGrp
                                 from eje in ejecutivoGrp.DefaultIfEmpty()
                                 
                                 join pago in context.MetricasPagos.AsNoTracking()
                                     on hecho.IdClientePlanProducto equals pago.IdClientePlanProducto into pagoGrp
                                 from pag in pagoGrp.DefaultIfEmpty()
                                 
                                 where hecho.CmpFechaVenta >= fechaDesde
                                    && hecho.CmpFechaVenta <= fechaHasta
                                    && eje.CedulaEjecutivo != null
                                 
                                 select new { hecho, pro, eje, pag };

        // Aplicar filtros de Sponsors ANTES de agrupar
        if (request.Sponsors != null && request.Sponsors.Any())
        {
            var sponsorIds = request.Sponsors
                .Where(s => int.TryParse(s, out _))
                .Select(int.Parse)
                .ToList();

            if (sponsorIds.Any())
            {
                queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación (ID_JSON) ANTES de agrupar
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    queryBase = queryBase.Where(x => x.hecho.IdJson != null && EF.Functions.Like(x.hecho.IdJson, pattern));
                }
            }
        }

        // Ahora agrupar y proyectar al DTO
        // Primero crear objeto anónimo con cálculos para que EF pueda traducirlo
        var ventasAgrupadas = queryBase
                                 .GroupBy(x => new 
                                 { 
                                     GrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
                                     Producto = x.pro != null ? x.pro.Producto : null,
                                     Plan = x.pro != null ? x.pro.PlanProducto : null,
                                     IdentificacionVendedor = x.eje.CedulaEjecutivo ?? string.Empty,
                                     NombreVendedor = x.eje.EjecutivoSponsor ?? string.Empty,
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
                                                                    (x.pag.CuotasCobradas == null || x.pag.CuotasCobradas <= 2)),
                                     Cancelaciones3Mas = g.Count(x => x.hecho.FechaCancelacion != null && 
                                                                      x.pag.CuotasCobradas != null && x.pag.CuotasCobradas >= 3)
                                 })
                                 .OrderByDescending(x => x.NumVentas);

        // Ahora proyectar al DTO con los cálculos de porcentajes
        var ventasPorVendedor = ventasAgrupadas.Select(x => new ReporteAlertasCancelacionesVendedorItemDto(
                                     x.GrupoProducto,
                                     x.Producto,
                                     x.Plan,
                                     x.IdentificacionVendedor,
                                     x.NombreVendedor,
                                     x.Sucursal,
                                     x.NumVentas,
                                     x.Cancelaciones02,
                                     x.NumVentas > 0 
                                         ? Math.Round((decimal)x.Cancelaciones02 / x.NumVentas * 100, 2)
                                         : 0,
                                     x.Cancelaciones3Mas,
                                     x.NumVentas > 0
                                         ? Math.Round((decimal)x.Cancelaciones3Mas / x.NumVentas * 100, 2)
                                         : 0
                                ));

        return ventasPorVendedor;
    }

    #endregion

    #region Devoluciones

    public async Task<(List<ReporteAlertasDevolucionesItemDto> Datos, int TotalRegistros)> ConsultarDevolucionesAsync(
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime fechaDesde,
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
            
            // El ordenamiento ya está aplicado en ConstruirQueryDevoluciones, solo aplicar paginación
            var datos = await query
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
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteAlertasDevolucionesItemDto>> ConsultarDevolucionesParaExportarAsync(
        ReporteAlertasDevolucionesExportarRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var consultaRequest = new ReporteAlertasDevolucionesConsultaRequest(
                request.FechaDesde,
                request.FechaHasta,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var resultados = await ConstruirQueryDevoluciones(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
            // El ordenamiento ya está aplicado en ConstruirQueryDevoluciones
            return await query.ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Devoluciones para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    private async Task<List<ReporteAlertasDevolucionesItemDto>> ConstruirQueryDevoluciones(
        ReportesDbContext context,
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        // RB1: Incluir solo registros con devolución registrada
        // RB2: "Valor devolución" corresponde al monto aplicado
        // Query base con objeto anónimo para aplicar filtros antes de proyectar
        var queryBase = from hecho in context.HechosContratos.AsNoTracking()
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
                       && dev.UltimaFechaDevolucion >= fechaDesde
                       && dev.UltimaFechaDevolucion <= fechaHasta
                    
                    select new { hecho, cli, eje, dev };

        // Aplicar filtros de Sponsors ANTES de proyectar
        if (request.Sponsors != null && request.Sponsors.Any())
        {
            var sponsorIds = request.Sponsors
                .Where(s => int.TryParse(s, out _))
                .Select(int.Parse)
                .ToList();

            if (sponsorIds.Any())
            {
                queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación (ID_JSON) ANTES de proyectar
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    queryBase = queryBase.Where(x => x.hecho.IdJson != null && EF.Functions.Like(x.hecho.IdJson, pattern));
                }
            }
        }

        // Ahora proyectar al DTO y parsear DESCRIPCION_JSON
        var datosAnonimos = await queryBase
            .Select(x => new
            {
                IdentificacionTitular = x.cli != null ? x.cli.Identificacion : null,
                NombreTitular = x.cli != null ? x.cli.NombresApellidos : null,
                ValoresDevueltos = x.dev.ValoresDevueltos ?? 0m,
                Estado = x.hecho.Estado,
                FechaCancelacion = x.hecho.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.hecho.FechaCancelacion.Value) : null,
                IdentificacionVendedor = x.eje != null ? x.eje.CedulaEjecutivo : null,
                NombreVendedor = x.eje != null ? x.eje.EjecutivoSponsor : null,
                DescripcionJson = x.hecho.DescripcionJson,
                FechaUltimaDevolucion = x.dev.UltimaFechaDevolucion.HasValue ? Formato.DateTimeToString(x.dev.UltimaFechaDevolucion.Value) : null
            })
            .ToListAsync(cancellationToken);

        var resultados = datosAnonimos.Select(x =>
        {
            var dto = new ReporteAlertasDevolucionesItemDto
            {
                IdentificacionTitular = x.IdentificacionTitular,
                NombreTitular = x.NombreTitular,
                ValoresDevueltos = x.ValoresDevueltos,
                Estado = x.Estado,
                FechaCancelacion = x.FechaCancelacion,
                IdentificacionVendedor = x.IdentificacionVendedor,
                NombreVendedor = x.NombreVendedor,
                FechaUltimaDevolucion = x.FechaUltimaDevolucion
            };

            // Parsear DESCRIPCION_JSON y agregar campos dinámicos
            if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
            {
                dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, _logger);
            }

        // Ordenar por fecha de devolución antes de proyectar (EF puede traducir esto a SQL)
        var queryOrdenada = queryBase
            .OrderByDescending(x => x.dev.UltimaFechaDevolucion);

        // Ahora proyectar al DTO
        var query = queryOrdenada.Select(x => new ReporteAlertasDevolucionesItemDto(
                        x.cli != null ? x.cli.Identificacion : null,
                        x.cli != null ? x.cli.NombresApellidos : null,
                        x.dev.ValoresDevueltos ?? 0m,
                        x.hecho.Estado,
                        x.hecho.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.hecho.FechaCancelacion.Value) : null,
                        x.eje != null ? x.eje.CedulaEjecutivo : null,
                        x.eje != null ? x.eje.EjecutivoSponsor : null,
                        x.hecho.IdJson, // Sucursal desde zonificación
                        x.dev.UltimaFechaDevolucion.HasValue ? Formato.DateTimeToString(x.dev.UltimaFechaDevolucion.Value) : null
                    ));

        return resultados;
    }

    #endregion
}

