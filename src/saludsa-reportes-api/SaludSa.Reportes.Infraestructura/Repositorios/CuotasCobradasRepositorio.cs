using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Cuotas Cobradas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class CuotasCobradasRepositorio : ICuotasCobradasRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<CuotasCobradasRepositorio> _logger;
    private readonly IMapper _mapper;

    public CuotasCobradasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<CuotasCobradasRepositorio> logger,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ReporteCuotasCobradasFiltrosDto> ObtenerFiltrosAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            _logger.LogInformation("Obteniendo filtros para Reporte de Cuotas Cobradas");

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
                    p.IdGrupoProducto,
                    p.IdEmpresa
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

            // Zonificaciones - Por ahora vacío, se debe obtener de forma dinámica según sponsor
            var zonificaciones = new List<ZonificacionFiltroDto>();

            _logger.LogInformation(
                "Filtros obtenidos: {Sponsors} sponsors, {Grupos} grupos, {Productos} productos, {Planes} planes",
                sponsors.Count, gruposProducto.Count, productos.Count, planes.Count);

            return new ReporteCuotasCobradasFiltrosDto(
                Sponsors: sponsors,
                GruposProducto: gruposProducto,
                Productos: productos,
                Planes: planes,
                Zonificaciones: zonificaciones
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<(List<ReporteCuotasCobradasItemDto> Datos, int TotalRegistros)> ConsultarCuotasCobradasAsync(
        ReporteCuotasCobradasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            _logger.LogInformation(
                "Consultando cuotas cobradas: FechaDesde={FechaDesde}, FechaHasta={FechaHasta}, Pagina={Pagina}",
                fechaDesde, fechaHasta, pagina);

            var query = ConstruirQueryCuotasCobradas(context, request, fechaDesde, fechaHasta);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            _logger.LogInformation("Total de registros encontrados: {Total}", totalRegistros);

            // Paginación
            var resultados = await query
                .OrderByDescending(x => x.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = resultados.Select(r => new ReporteCuotasCobradasItemDto(
                FechaVenta: Formato.DateTimeToString(r.FechaVenta),
                IdentificacionTitular: r.IdentificacionTitular,
                NombreTitular: r.NombreTitular,
                Zonificacion: r.Zonificacion,
                IdentificacionVendedor: r.IdentificacionVendedor,
                NombreVendedor: r.NombreVendedor,
                CuotasCobradas: r.CuotasCobradas ?? 0,
                FechaCoberturaDesde: Formato.DateTimeToString(r.FechaCoberturaDesde),
                FechaRealUltimoPago: Formato.DateTimeToString(r.FechaRealUltimoPago),
                Estado: r.Estado,
                MotivoCancelacion: r.MotivoCancelacion,
                IdentificacionContratante: r.IdentificacionContratante,
                NombreContratante: r.NombreContratante
            )).ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar cuotas cobradas: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<ReporteCuotasCobradasItemDto>> ConsultarCuotasCobradasParaExportarAsync(
        ReporteCuotasCobradasExportarRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            _logger.LogInformation(
                "Exportando cuotas cobradas: FechaDesde={FechaDesde}, FechaHasta={FechaHasta}",
                fechaDesde, fechaHasta);

            var consultaRequest = new ReporteCuotasCobradasConsultaRequest(
                Formato.DateTimeToString(fechaDesde) ?? string.Empty,
                Formato.DateTimeToString(fechaHasta) ?? string.Empty,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes,
                request.Zonificaciones
            )
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var query = ConstruirQueryCuotasCobradas(context, consultaRequest, fechaDesde, fechaHasta);

            // Sin límite para exportación
            var resultados = await query
                .OrderByDescending(x => x.FechaVenta)
                .ToListAsync(cancellationToken);

            _logger.LogInformation("Exportación completada: {Total} registros", resultados.Count);

            var datos = resultados.Select(r => new ReporteCuotasCobradasItemDto(
                FechaVenta: Formato.DateTimeToString(r.FechaVenta),
                IdentificacionTitular: r.IdentificacionTitular,
                NombreTitular: r.NombreTitular,
                Zonificacion: r.Zonificacion,
                IdentificacionVendedor: r.IdentificacionVendedor,
                NombreVendedor: r.NombreVendedor,
                CuotasCobradas: r.CuotasCobradas ?? 0,
                FechaCoberturaDesde: Formato.DateTimeToString(r.FechaCoberturaDesde),
                FechaRealUltimoPago: Formato.DateTimeToString(r.FechaRealUltimoPago),
                Estado: r.Estado,
                MotivoCancelacion: r.MotivoCancelacion,
                IdentificacionContratante: r.IdentificacionContratante,
                NombreContratante: r.NombreContratante
            )).ToList();

            return datos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al exportar cuotas cobradas: {Mensaje}", ex.Message);
            throw;
        }
    }

    // Métodos privados auxiliares

    private IQueryable<CuotasCobradasQueryResult> ConstruirQueryCuotasCobradas(
        ReportesDbContext context,
        ReporteCuotasCobradasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta)
    {
        var query = from hecho in context.HechosContratos
                    join cliente in context.DimClientes
                        on hecho.IdCliente equals cliente.IdCliente into clienteGrp
                    from cli in clienteGrp.DefaultIfEmpty()

                    join titular in context.DimTitulares
                        on hecho.IdClientePlanProducto equals titular.IdClientePlanProducto into titularGrp
                    from tit in titularGrp.DefaultIfEmpty()

                    join ejecutivo in context.DimEjecutivos
                        on hecho.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGrp
                    from eje in ejecutivoGrp.DefaultIfEmpty()

                    join producto in context.DimProductos
                        on hecho.IdProducto equals producto.IdProducto into productoGrp
                    from pro in productoGrp.DefaultIfEmpty()

                    join pago in context.MetricasPagos
                        on hecho.IdClientePlanProducto equals pago.IdClientePlanProducto into pagoGrp
                    from pag in pagoGrp.DefaultIfEmpty()

                    where hecho.CmpFechaVenta >= fechaDesde
                       && hecho.CmpFechaVenta <= fechaHasta

                    select new CuotasCobradasQueryResult
                    {
                        // Datos del reporte
                        FechaVenta = hecho.CmpFechaVenta,
                        IdentificacionTitular = cli != null ? cli.Identificacion : null,
                        NombreTitular = cli != null ? cli.NombresApellidos : null,
                        Zonificacion = hecho.IdJson,
                        IdentificacionVendedor = eje != null ? eje.CedulaEjecutivo : null,
                        NombreVendedor = eje != null ? eje.EjecutivoSponsor : null,
                        CuotasCobradas = pag != null ? pag.CuotasCobradas : 0,
                        FechaCoberturaDesde = hecho.FechaCoberturaDesde,
                        FechaRealUltimoPago = pag != null ? pag.FechaRealUltimoPago : null,
                        Estado = hecho.Estado,
                        MotivoCancelacion = hecho.MotivoCancelacion,
                        IdentificacionContratante = tit != null ? tit.CedulaTitularPagador : null,
                        NombreContratante = tit != null ? tit.TitularPagador : null,

                        // Campos para filtros
                        SponsorId = hecho.IdEmpresa ?? 0,
                        GrupoProductoId = pro != null ? pro.IdGrupoProducto ?? 0 : 0,
                        ProductoId = hecho.IdProducto ?? 0,
                        PlanId = hecho.IdPlanProducto ?? 0
                    };

        // Aplicar filtros adicionales
        query = AplicarFiltros(query, request);

        return query;
    }

    private IQueryable<CuotasCobradasQueryResult> AplicarFiltros(
        IQueryable<CuotasCobradasQueryResult> query,
        ReporteCuotasCobradasConsultaRequest request)
    {
        // Filtro por Sponsors
        if (request.Sponsors != null && request.Sponsors.Any())
        {
            var sponsorIds = request.Sponsors
                .Where(s => short.TryParse(s, out _))
                .Select(short.Parse)
                .ToList();

            if (sponsorIds.Any())
            {
                query = query.Where(x => sponsorIds.Contains((short)x.SponsorId));
            }
        }

        // Filtro por Grupos de Producto
        if (request.GruposProducto != null && request.GruposProducto.Any())
        {
            var grupoIds = request.GruposProducto
                .Where(g => short.TryParse(g, out _))
                .Select(short.Parse)
                .ToList();

            if (grupoIds.Any())
            {
                query = query.Where(x => grupoIds.Contains((short)x.GrupoProductoId));
            }
        }

        // Filtro por Productos
        if (request.Productos != null && request.Productos.Any())
        {
            var productoIds = request.Productos
                .Where(p => int.TryParse(p, out _))
                .Select(int.Parse)
                .ToList();

            if (productoIds.Any())
            {
                query = query.Where(x => productoIds.Contains(x.ProductoId));
            }
        }

        // Filtro por Planes
        if (request.Planes != null && request.Planes.Any())
        {
            var planIds = request.Planes
                .Where(p => int.TryParse(p, out _))
                .Select(int.Parse)
                .ToList();

            if (planIds.Any())
            {
                query = query.Where(x => planIds.Contains(x.PlanId));
            }
        }

        // TODO: Implementar filtro por zonificación dinámica
        // Esto requiere parsear el JSON de IdJson y filtrar según la jerarquía

        return query;
    }

    // Clase interna para resultado de query
    private class CuotasCobradasQueryResult
    {
        public DateTime? FechaVenta { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public string? Zonificacion { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public long? CuotasCobradas { get; set; }
        public DateTime? FechaCoberturaDesde { get; set; }
        public DateTime? FechaRealUltimoPago { get; set; }
        public string? Estado { get; set; }
        public string? MotivoCancelacion { get; set; }
        public string? IdentificacionContratante { get; set; }
        public string? NombreContratante { get; set; }

        // Campos para filtros
        public int SponsorId { get; set; }
        public int GrupoProductoId { get; set; }
        public int ProductoId { get; set; }
        public int PlanId { get; set; }
    }
}

