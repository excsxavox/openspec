using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Alertas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class AlertasRepositorio : IAlertasRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<AlertasRepositorio> _logger;
    private readonly IMapper _mapper;

    public AlertasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<AlertasRepositorio> logger,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    #region Filtros

    public async Task<ReporteAlertasFiltrosDto> ObtenerFiltrosAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            _logger.LogInformation("Obteniendo filtros para Reporte de Alertas");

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
                    p.CmpNombreGrupoProducto,
                    p.IdEmpresa
                })
                .Distinct()
                .OrderBy(g => g.CmpNombreGrupoProducto)
                .Select(g => new GrupoProductoFiltroDto(
                    g.IdGrupoProducto.ToString()!,
                    g.IdGrupoProducto.ToString()!,
                    g.CmpNombreGrupoProducto!,
                    g.IdEmpresa.ToString()!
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

            _logger.LogInformation(
                "Filtros obtenidos: {Sponsors} sponsors, {Grupos} grupos, {Productos} productos, {Planes} planes, {Vendedores} vendedores",
                sponsors.Count, gruposProducto.Count, productos.Count, planes.Count, vendedores.Count);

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
            _logger.LogError(ex, "Error al obtener filtros de Alertas: {Mensaje}", ex.Message);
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

            var query = ConstruirQueryReventas(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await query.CountAsync(cancellationToken);
            
            var datos = await query
                .OrderByDescending(x => x.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Re-ventas: {Mensaje}", ex.Message);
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

            var query = ConstruirQueryReventas(context, consultaRequest, fechaDesde, fechaHasta);
            
            return await query
                .OrderByDescending(x => x.FechaVenta)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Re-ventas para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }

    private IQueryable<ReporteAlertasReventasItemDto> ConstruirQueryReventas(
        ReportesDbContext context,
        ReporteAlertasReventasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta)
    {
        // Subconsulta: contratos que tienen una venta anterior cancelada del mismo cliente
        // RB1: Coincidencia por Identificación Cliente
        // RB2: Debe existir Fecha Venta y Fecha Cancelación de una venta previa
        // RB3: Debe existir una nueva venta del mismo cliente después de cancelación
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
                    
                    // Buscar si existe un contrato previo cancelado del mismo cliente
                    join previo in context.HechosContratos.AsNoTracking()
                        on hecho.IdCliente equals previo.IdCliente into previoGrp
                    from prev in previoGrp.DefaultIfEmpty()
                    
                    where hecho.CmpFechaVenta >= fechaDesde
                       && hecho.CmpFechaVenta <= fechaHasta
                       && prev != null
                       && prev.FechaCancelacion != null
                       && prev.FechaCancelacion < hecho.CmpFechaVenta
                       && prev.IdClientePlanProducto != hecho.IdClientePlanProducto
                    
                    select new ReporteAlertasReventasItemDto(
                        pro != null ? pro.CmpNombreGrupoProducto : null,
                        pro != null ? pro.Producto : null,
                        pro != null ? pro.PlanProducto : null,
                        cli != null ? cli.Identificacion : null,
                        cli != null ? cli.NombresApellidos : null,
                        cli != null ? cli.Direccion : null,
                        hecho.CmpFechaVenta.HasValue ? Formato.DateTimeToString(hecho.CmpFechaVenta.Value) : null,
                        prev.FechaCancelacion.HasValue ? Formato.DateTimeToString(prev.FechaCancelacion.Value) : null,
                        pag != null ? pag.CuotasCobradas : 0,
                        eje != null ? eje.CedulaEjecutivo : null,
                        eje != null ? eje.EjecutivoSponsor : null,
                        hecho.IdJson, // Sucursal desde zonificación
                        hecho.Estado
                    );

        // Aplicar filtros
        query = AplicarFiltrosReventas(query, request, context);

        return query.Distinct();
    }

    private IQueryable<ReporteAlertasReventasItemDto> AplicarFiltrosReventas(
        IQueryable<ReporteAlertasReventasItemDto> query,
        ReporteAlertasReventasConsultaRequest request,
        ReportesDbContext context)
    {
        // Los filtros se aplicarán sobre HechosContratos antes de la proyección
        // Por ahora retornamos la query tal cual
        return query;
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

            var query = ConstruirQueryCancelacionesCuota01(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await query.CountAsync(cancellationToken);
            
            var datos = await query
                .OrderByDescending(x => x.FechaCancelacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Cancelaciones Cuota 0-1: {Mensaje}", ex.Message);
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

            var query = ConstruirQueryCancelacionesCuota01(context, consultaRequest, fechaDesde, fechaHasta);
            
            return await query
                .OrderByDescending(x => x.FechaCancelacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Cancelaciones Cuota 0-1 para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }

    private IQueryable<ReporteAlertasCancelacionesCuota01ItemDto> ConstruirQueryCancelacionesCuota01(
        ReportesDbContext context,
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta)
    {
        // RB1: Incluir planes cancelados con Nº Cuotas cobradas = 0 o 1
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
                    
                    where hecho.FechaCancelacion >= fechaDesde
                       && hecho.FechaCancelacion <= fechaHasta
                       && hecho.FechaCancelacion != null
                       && (pag == null || pag.CuotasCobradas == 0 || pag.CuotasCobradas == 1)
                    
                    select new ReporteAlertasCancelacionesCuota01ItemDto(
                        pro != null ? pro.CmpNombreGrupoProducto : null,
                        pro != null ? pro.Producto : null,
                        pro != null ? pro.PlanProducto : null,
                        cli != null ? cli.Identificacion : null,
                        cli != null ? cli.NombresApellidos : null,
                        cli != null ? cli.Direccion : null,
                        hecho.CmpFechaVenta.HasValue ? Formato.DateTimeToString(hecho.CmpFechaVenta.Value) : null,
                        hecho.FechaCancelacion.HasValue ? Formato.DateTimeToString(hecho.FechaCancelacion.Value) : null,
                        pag != null ? pag.CuotasCobradas : 0,
                        eje != null ? eje.CedulaEjecutivo : null,
                        eje != null ? eje.EjecutivoSponsor : null,
                        hecho.IdJson,
                        hecho.Estado
                    );

        // Aplicar filtros por Sponsors
        if (request.Sponsors != null && request.Sponsors.Any())
        {
            var sponsorIds = request.Sponsors
                .Where(s => short.TryParse(s, out _))
                .Select(short.Parse)
                .ToList();

            if (sponsorIds.Any())
            {
                query = from item in query
                        join hecho in context.HechosContratos.AsNoTracking()
                            on true equals true
                        where sponsorIds.Contains((short)(hecho.IdEmpresa ?? 0))
                        select item;
            }
        }

        return query;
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

            var query = ConstruirQueryCancelacionesVendedor(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await query.CountAsync(cancellationToken);
            
            var datos = await query
                .OrderByDescending(x => x.NumVentas)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Cancelaciones por Vendedor: {Mensaje}", ex.Message);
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

            var query = ConstruirQueryCancelacionesVendedor(context, consultaRequest, fechaDesde, fechaHasta);
            
            return await query
                .OrderByDescending(x => x.NumVentas)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Cancelaciones por Vendedor para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }

    private IQueryable<ReporteAlertasCancelacionesVendedorItemDto> ConstruirQueryCancelacionesVendedor(
        ReportesDbContext context,
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta)
    {
        // Agrupa por vendedor y calcula las métricas
        // RB1: "Número de ventas" = total de ventas del vendedor en el período seleccionado
        // RB2: "Planes cancelados 0–2 cuotas" = cancelaciones con cuotas pagadas 0 a 2
        // RB4: % CANCELACIONES = (Cancelados / Ventas) * 100
        var ventasPorVendedor = from hecho in context.HechosContratos.AsNoTracking()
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
                                    && eje != null
                                 
                                 group new { hecho, pro, eje, pag } 
                                 by new 
                                 { 
                                     GrupoProducto = pro != null ? pro.CmpNombreGrupoProducto : null,
                                     Producto = pro != null ? pro.Producto : null,
                                     Plan = pro != null ? pro.PlanProducto : null,
                                     IdentificacionVendedor = eje.CedulaEjecutivo,
                                     NombreVendedor = eje.EjecutivoSponsor,
                                     Sucursal = eje.Sucursal
                                 } into g
                                 
                                 select new ReporteAlertasCancelacionesVendedorItemDto(
                                     g.Key.GrupoProducto,
                                     g.Key.Producto,
                                     g.Key.Plan,
                                     g.Key.IdentificacionVendedor,
                                     g.Key.NombreVendedor,
                                     g.Key.Sucursal,
                                     g.Count(), // NumVentas
                                     g.Count(x => x.hecho.FechaCancelacion != null && 
                                                  (x.pag == null || x.pag.CuotasCobradas <= 2)), // Cancelaciones 0-2
                                     g.Count() > 0 
                                         ? Math.Round((decimal)g.Count(x => x.hecho.FechaCancelacion != null && 
                                                       (x.pag == null || x.pag.CuotasCobradas <= 2)) / g.Count() * 100, 2)
                                         : 0, // % Cancelaciones 0-2
                                     g.Count(x => x.hecho.FechaCancelacion != null && 
                                                  x.pag != null && x.pag.CuotasCobradas >= 3), // Cancelaciones 3+
                                     g.Count() > 0
                                         ? Math.Round((decimal)g.Count(x => x.hecho.FechaCancelacion != null && 
                                                       x.pag != null && x.pag.CuotasCobradas >= 3) / g.Count() * 100, 2)
                                         : 0 // % Cancelaciones 3+
                                 );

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

            var query = ConstruirQueryDevoluciones(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await query.CountAsync(cancellationToken);
            
            var datos = await query
                .OrderByDescending(x => x.FechaUltimaDevolucion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Devoluciones: {Mensaje}", ex.Message);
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

            var query = ConstruirQueryDevoluciones(context, consultaRequest, fechaDesde, fechaHasta);
            
            return await query
                .OrderByDescending(x => x.FechaUltimaDevolucion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Devoluciones para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }

    private IQueryable<ReporteAlertasDevolucionesItemDto> ConstruirQueryDevoluciones(
        ReportesDbContext context,
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta)
    {
        // RB1: Incluir solo registros con devolución registrada
        // RB2: "Valor devolución" corresponde al monto aplicado
        var query = from hecho in context.HechosContratos.AsNoTracking()
                    join cliente in context.DimClientes.AsNoTracking()
                        on hecho.IdCliente equals cliente.IdCliente into clienteGrp
                    from cli in clienteGrp.DefaultIfEmpty()
                    
                    join ejecutivo in context.DimEjecutivos.AsNoTracking()
                        on hecho.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGrp
                    from eje in ejecutivoGrp.DefaultIfEmpty()
                    
                    join devolucion in context.MetricasDevoluciones.AsNoTracking()
                        on hecho.IdClientePlanProducto equals devolucion.IdClientePlanProducto into devolucionGrp
                    from dev in devolucionGrp.DefaultIfEmpty()
                    
                    where dev != null
                       && dev.ValoresDevueltos > 0
                       && dev.UltimaFechaDevolucion >= fechaDesde
                       && dev.UltimaFechaDevolucion <= fechaHasta
                    
                    select new ReporteAlertasDevolucionesItemDto(
                        cli != null ? cli.Identificacion : null,
                        cli != null ? cli.NombresApellidos : null,
                        dev.ValoresDevueltos,
                        hecho.Estado,
                        hecho.FechaCancelacion.HasValue ? Formato.DateTimeToString(hecho.FechaCancelacion.Value) : null,
                        eje != null ? eje.CedulaEjecutivo : null,
                        eje != null ? eje.EjecutivoSponsor : null,
                        hecho.IdJson, // Sucursal desde zonificación
                        dev.UltimaFechaDevolucion.HasValue ? Formato.DateTimeToString(dev.UltimaFechaDevolucion.Value) : null
                    );

        return query;
    }

    #endregion
}

