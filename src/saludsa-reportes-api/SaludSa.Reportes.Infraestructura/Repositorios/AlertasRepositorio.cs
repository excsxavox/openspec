using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Helpers;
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

            var resultados = await ConstruirQueryReventas(context, request, fechaDesde, fechaHasta, cancellationToken);
            
            var totalRegistros = resultados.Count;
            
            var datos = resultados
                .OrderByDescending(x => x.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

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

            var resultados = await ConstruirQueryReventas(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
            return resultados
                .OrderByDescending(x => x.FechaVenta)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Re-ventas para exportar: {Mensaje}", ex.Message);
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
                       && prev != null
                       && prev.FechaCancelacion != null
                       && prev.FechaCancelacion < hecho.CmpFechaVenta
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
                _logger.LogInformation("Aplicando filtro de sponsors en Reventas: {Sponsors}", string.Join(", ", sponsorIds));
                queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación (ID_JSON) ANTES de proyectar
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _logger);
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
                GrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
                Producto = x.pro != null ? x.pro.Producto : null,
                Plan = x.pro != null ? x.pro.PlanProducto : null,
                IdentificacionTitular = x.cli != null ? x.cli.Identificacion : null,
                NombreTitular = x.cli != null ? x.cli.NombresApellidos : null,
                DireccionInmueble = x.cli != null ? x.cli.Ciudad : null,
                FechaVenta = x.hecho.CmpFechaVenta.HasValue ? Formato.DateTimeToString(x.hecho.CmpFechaVenta.Value) : null,
                FechaCancelacion = x.prev.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.prev.FechaCancelacion.Value) : null,
                CuotasCobradas = (int)(x.pag != null ? x.pag.CuotasCobradas ?? 0 : 0),
                IdentificacionVendedor = x.eje != null ? x.eje.CedulaEjecutivo : null,
                NombreVendedor = x.eje != null ? x.eje.EjecutivoSponsor : null,
                DescripcionJson = x.hecho.DescripcionJson,
                Estado = x.hecho.Estado
            })
            .Distinct()
            .ToListAsync(cancellationToken);

        var resultados = datosAnonimos.Select(x =>
        {
            var dto = new ReporteAlertasReventasItemDto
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
            };

            // Parsear DESCRIPCION_JSON y agregar campos dinámicos
            if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
            {
                dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, _logger);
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
            
            var datos = resultados
                .OrderByDescending(x => x.FechaCancelacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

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

            var resultados = await ConstruirQueryCancelacionesCuota01(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
            return resultados
                .OrderByDescending(x => x.FechaCancelacion)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Cancelaciones Cuota 0-1 para exportar: {Mensaje}", ex.Message);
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
                       && (pag == null || pag.CuotasCobradas == 0 || pag.CuotasCobradas == 1)
                    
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
                _logger.LogInformation("Aplicando filtro de sponsors en CancelacionesCuota01: {Sponsors}", string.Join(", ", sponsorIds));
                queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación (ID_JSON) ANTES de proyectar
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _logger);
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
                GrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
                Producto = x.pro != null ? x.pro.Producto : null,
                Plan = x.pro != null ? x.pro.PlanProducto : null,
                IdentificacionTitular = x.cli != null ? x.cli.Identificacion : null,
                NombreTitular = x.cli != null ? x.cli.NombresApellidos : null,
                DireccionInmueble = x.cli != null ? x.cli.Ciudad : null,
                FechaVenta = x.hecho.CmpFechaVenta.HasValue ? Formato.DateTimeToString(x.hecho.CmpFechaVenta.Value) : null,
                FechaCancelacion = x.hecho.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.hecho.FechaCancelacion.Value) : null,
                CuotasCobradas = (int)(x.pag != null ? x.pag.CuotasCobradas ?? 0 : 0),
                IdentificacionVendedor = x.eje != null ? x.eje.CedulaEjecutivo : null,
                NombreVendedor = x.eje != null ? x.eje.EjecutivoSponsor : null,
                DescripcionJson = x.hecho.DescripcionJson,
                Estado = x.hecho.Estado
            })
            .ToListAsync(cancellationToken);

        var resultados = datosAnonimos.Select(x =>
        {
            var dto = new ReporteAlertasCancelacionesCuota01ItemDto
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
            };

            // Parsear DESCRIPCION_JSON y agregar campos dinámicos
            if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
            {
                dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, _logger);
            }

            return dto;
        }).ToList();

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
            
            var datos = resultados
                .OrderByDescending(x => x.NumVentas)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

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

            var resultados = await ConstruirQueryCancelacionesVendedor(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
            return resultados
                .OrderByDescending(x => x.NumVentas)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Cancelaciones por Vendedor para exportar: {Mensaje}", ex.Message);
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
                                    && eje != null
                                 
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
                _logger.LogInformation("Aplicando filtro de sponsors en CancelacionesVendedor: {Sponsors}", string.Join(", ", sponsorIds));
                queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación (ID_JSON) ANTES de agrupar
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _logger);
                if (pattern != null)
                {
                    queryBase = queryBase.Where(x => x.hecho.IdJson != null && EF.Functions.Like(x.hecho.IdJson, pattern));
                }
            }
        }

        // Ahora agrupar y proyectar al DTO
        var resultadosAgrupados = await queryBase
                                 .GroupBy(x => new 
                                 { 
                                     GrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,
                                     Producto = x.pro != null ? x.pro.Producto : null,
                                     Plan = x.pro != null ? x.pro.PlanProducto : null,
                                     IdentificacionVendedor = x.eje.CedulaEjecutivo,
                                     NombreVendedor = x.eje.EjecutivoSponsor,
                                     DescripcionJson = x.hecho.DescripcionJson // Guardar para parsear después
                                 })
                                 .Select(g => new
                                 {
                                     g.Key.GrupoProducto,
                                     g.Key.Producto,
                                     g.Key.Plan,
                                     g.Key.IdentificacionVendedor,
                                     g.Key.NombreVendedor,
                                     g.Key.DescripcionJson,
                                     NumVentas = g.Count(),
                                     CancelacionesCuota02 = g.Count(x => x.hecho.FechaCancelacion != null && 
                                                  (x.pag == null || x.pag.CuotasCobradas <= 2)),
                                     PorcentajeCancelacionesCuota02 = g.Count() > 0 
                                         ? Math.Round((decimal)g.Count(x => x.hecho.FechaCancelacion != null && 
                                                       (x.pag == null || x.pag.CuotasCobradas <= 2)) / g.Count() * 100, 2)
                                         : 0,
                                     CancelacionesCuota3Mas = g.Count(x => x.hecho.FechaCancelacion != null && 
                                                  x.pag != null && x.pag.CuotasCobradas >= 3),
                                     PorcentajeCancelacionesCuota3Mas = g.Count() > 0
                                         ? Math.Round((decimal)g.Count(x => x.hecho.FechaCancelacion != null && 
                                                       x.pag != null && x.pag.CuotasCobradas >= 3) / g.Count() * 100, 2)
                                         : 0
                                })
                                .ToListAsync(cancellationToken);

        var ventasPorVendedor = resultadosAgrupados.Select(x =>
        {
            var dto = new ReporteAlertasCancelacionesVendedorItemDto
            {
                GrupoProducto = x.GrupoProducto,
                Producto = x.Producto,
                Plan = x.Plan,
                IdentificacionVendedor = x.IdentificacionVendedor,
                NombreVendedor = x.NombreVendedor,
                NumVentas = x.NumVentas,
                CancelacionesCuota02 = x.CancelacionesCuota02,
                PorcentajeCancelacionesCuota02 = x.PorcentajeCancelacionesCuota02,
                CancelacionesCuota3Mas = x.CancelacionesCuota3Mas,
                PorcentajeCancelacionesCuota3Mas = x.PorcentajeCancelacionesCuota3Mas
            };

            // Parsear DESCRIPCION_JSON y agregar campos dinámicos
            if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
            {
                dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, _logger);
            }

            return dto;
        }).ToList();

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
            
            var datos = resultados
                .OrderByDescending(x => x.FechaUltimaDevolucion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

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

            var resultados = await ConstruirQueryDevoluciones(context, consultaRequest, fechaDesde, fechaHasta, cancellationToken);
            
            return resultados
                .OrderByDescending(x => x.FechaUltimaDevolucion)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Devoluciones para exportar: {Mensaje}", ex.Message);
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
                    
                    where dev != null
                       && dev.ValoresDevueltos > 0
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
                _logger.LogInformation("Aplicando filtro de sponsors en Devoluciones: {Sponsors}", string.Join(", ", sponsorIds));
                queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && sponsorIds.Contains(x.hecho.IdSponsor.Value));
            }
        }

        // Aplicar filtros dinámicos de zonificación (ID_JSON) ANTES de proyectar
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _logger);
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

            return dto;
        }).ToList();

        return resultados;
    }

    #endregion
}

