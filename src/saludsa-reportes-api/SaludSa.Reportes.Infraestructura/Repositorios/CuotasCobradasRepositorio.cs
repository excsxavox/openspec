using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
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
/// Implementación del repositorio de Cuotas Cobradas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class CuotasCobradasRepositorio : ICuotasCobradasRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Tipo interno que representa el resultado del join de todas las tablas
    /// </summary>
    private sealed class JoinResultCuotas
    {
        public HechoContrato hecho { get; set; } = null!;
        public DimCliente? cli { get; set; }
        public DimTitular? tit { get; set; }
        public DimEjecutivo? eje { get; set; }
        public DimProducto? pro { get; set; }
        public MetricaPago? pag { get; set; }
    }

    public CuotasCobradasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ReporteCuotasCobradasFiltrosDto> ObtenerFiltrosAsync(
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
            _loggerEventGrid.Error(
                "Error al obtener filtros",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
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

            var query = ConstruirQueryCuotasCobradas(context, request, fechaDesde, fechaHasta);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Paginación
            var resultados = await query
                .OrderByDescending(x => x.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = resultados.Select(r =>
            {
                var dto = new ReporteCuotasCobradasItemDto
                {
                    FechaVenta = Formato.DateTimeToString(r.FechaVenta),
                    IdentificacionTitular = r.IdentificacionTitular,
                    NombreTitular = r.NombreTitular,
                    IdentificacionVendedor = r.IdentificacionVendedor,
                    NombreVendedor = r.NombreVendedor,
                    CuotasCobradas = r.CuotasCobradas ?? 0,
                    FechaCoberturaDesde = Formato.DateTimeToString(r.FechaCoberturaDesde),
                    FechaRealUltimoPago = Formato.DateTimeToString(r.FechaRealUltimoPago),
                    Estado = r.Estado,
                    MotivoCancelacion = r.MotivoCancelacion,
                    IdentificacionContratante = r.IdentificacionContratante,
                    NombreContratante = r.NombreContratante
                };

                // Parsear DESCRIPCION_JSON y agregar campos dinámicos
                if (!string.IsNullOrWhiteSpace(r.Zonificacion))
                {
                    dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(r.Zonificacion, null);
                }

                return dto;
            }).ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar cuotas cobradas",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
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


            var datos = resultados.Select(r =>
            {
                var dto = new ReporteCuotasCobradasItemDto
                {
                    FechaVenta = Formato.DateTimeToString(r.FechaVenta),
                    IdentificacionTitular = r.IdentificacionTitular,
                    NombreTitular = r.NombreTitular,
                    IdentificacionVendedor = r.IdentificacionVendedor,
                    NombreVendedor = r.NombreVendedor,
                    CuotasCobradas = r.CuotasCobradas ?? 0,
                    FechaCoberturaDesde = Formato.DateTimeToString(r.FechaCoberturaDesde),
                    FechaRealUltimoPago = Formato.DateTimeToString(r.FechaRealUltimoPago),
                    Estado = r.Estado,
                    MotivoCancelacion = r.MotivoCancelacion,
                    IdentificacionContratante = r.IdentificacionContratante,
                    NombreContratante = r.NombreContratante
                };

                // Parsear DESCRIPCION_JSON y agregar campos dinámicos
                if (!string.IsNullOrWhiteSpace(r.Zonificacion))
                {
                    dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(r.Zonificacion, null);
                }

                return dto;
            }).ToList();

            return datos;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al exportar cuotas cobradas",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    // Métodos privados auxiliares

    private static IQueryable<CuotasCobradasQueryResult> ConstruirQueryCuotasCobradas(
        ReportesDbContext context,
        ReporteCuotasCobradasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta)
    {
        var queryBase = ConstruirQueryBaseCuotasCobradas(context, fechaDesde, fechaHasta);
        queryBase = AplicarTodosLosFiltrosCuotas(queryBase, request);
        return ProyectarACuotasCobradasQueryResult(queryBase);
    }

    private static IQueryable<JoinResultCuotas> ConstruirQueryBaseCuotasCobradas(
        ReportesDbContext context,
        DateTime fechaDesde,
        DateTime fechaHasta)
    {
        return from hecho in context.HechosContratos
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
               select new JoinResultCuotas { hecho = hecho, cli = cli, tit = tit, eje = eje, pro = pro, pag = pag };
    }

    private static IQueryable<JoinResultCuotas> AplicarTodosLosFiltrosCuotas(
        IQueryable<JoinResultCuotas> queryBase,
        ReporteCuotasCobradasConsultaRequest request)
    {
        queryBase = AplicarFiltroSponsorsCuotas(queryBase, request.Sponsors);
        queryBase = AplicarFiltroGruposProductoCuotas(queryBase, request.GruposProducto);
        queryBase = AplicarFiltroProductosCuotas(queryBase, request.Productos);
        queryBase = AplicarFiltroPlanesCuotas(queryBase, request.Planes);
        queryBase = AplicarFiltrosDinamicosCuotas(queryBase, request.FiltrosDinamicos);
        return queryBase;
    }

    private static IQueryable<CuotasCobradasQueryResult> ProyectarACuotasCobradasQueryResult(
        IQueryable<JoinResultCuotas> queryBase)
    {
        return queryBase.Select(x => new CuotasCobradasQueryResult
        {
            // Datos del reporte
            FechaVenta = x.hecho.CmpFechaVenta,
            IdentificacionTitular = ObtenerCedulaTitularPagador(x),
            NombreTitular = ObtenerTitularPagador(x),
            Zonificacion = x.hecho.DescripcionJson,
            IdentificacionVendedor = ObtenerCedulaEjecutivo(x),
            NombreVendedor = ObtenerEjecutivoSponsor(x),
            CuotasCobradas = ObtenerCuotasCobradas(x),
            FechaCoberturaDesde = x.hecho.FechaCoberturaDesde,
            FechaRealUltimoPago = ObtenerFechaRealUltimoPago(x),
            Estado = x.hecho.Estado,
            MotivoCancelacion = x.hecho.MotivoCancelacion,
            IdentificacionContratante = ObtenerIdentificacionContratante(x),
            NombreContratante = ObtenerNombreContratante(x),

            // Campos para filtros
            SponsorId = x.hecho.IdSponsor ?? 0,
            GrupoProductoId = ObtenerGrupoProductoId(x),
            ProductoId = x.hecho.IdProducto ?? 0,
            PlanId = x.hecho.IdPlanProducto ?? 0
        });
    }

    private static string? ObtenerCedulaTitularPagador(JoinResultCuotas x) => x.tit?.CedulaTitularPagador;
    private static string? ObtenerTitularPagador(JoinResultCuotas x) => x.tit?.TitularPagador;
    private static string? ObtenerCedulaEjecutivo(JoinResultCuotas x) => x.eje?.CedulaEjecutivo;
    private static string? ObtenerEjecutivoSponsor(JoinResultCuotas x) => x.eje?.EjecutivoSponsor;
    private static long ObtenerCuotasCobradas(JoinResultCuotas x) => x.pag?.CuotasCobradas ?? 0;
    private static DateTime? ObtenerFechaRealUltimoPago(JoinResultCuotas x) => x.pag?.FechaRealUltimoPago;
    private static string? ObtenerIdentificacionContratante(JoinResultCuotas x) => x.cli?.Identificacion;
    private static string? ObtenerNombreContratante(JoinResultCuotas x) => x.cli?.NombresApellidos;
    private static int ObtenerGrupoProductoId(JoinResultCuotas x) => x.pro?.IdGrupoProducto ?? 0;


    // Clase interna para resultado de query
    private sealed class CuotasCobradasQueryResult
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


    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();
    }

    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }

    private static IQueryable<JoinResultCuotas> AplicarFiltroSponsorsCuotas(
        IQueryable<JoinResultCuotas> queryBase,
        List<string>? sponsors)
    {
        var idsSponsors = ParsearIdsInt(sponsors);
        if (idsSponsors.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hecho.IdSponsor != null && idsSponsors.Contains(x.hecho.IdSponsor.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResultCuotas> AplicarFiltroGruposProductoCuotas(
        IQueryable<JoinResultCuotas> queryBase,
        List<string>? gruposProducto)
    {
        var idsGruposProducto = ParsearIdsShort(gruposProducto);
        if (idsGruposProducto.Count > 0)
        {
            queryBase = queryBase.Where(x => x.pro != null && x.pro.IdGrupoProducto != null && idsGruposProducto.Contains(x.pro.IdGrupoProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResultCuotas> AplicarFiltroProductosCuotas(
        IQueryable<JoinResultCuotas> queryBase,
        List<string>? productos)
    {
        var idsProductos = ParsearIdsInt(productos);
        if (idsProductos.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hecho.IdProducto != null && idsProductos.Contains(x.hecho.IdProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResultCuotas> AplicarFiltroPlanesCuotas(
        IQueryable<JoinResultCuotas> queryBase,
        List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            queryBase = queryBase.Where(x => x.hecho.IdPlanProducto != null && idsPlanes.Contains(x.hecho.IdPlanProducto.Value));
        }
        return queryBase;
    }

    private static IQueryable<JoinResultCuotas> AplicarFiltrosDinamicosCuotas(
        IQueryable<JoinResultCuotas> queryBase,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return queryBase;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                queryBase = queryBase.Where(x => x.hecho.IdJson != null && EF.Functions.Like(x.hecho.IdJson, pattern));
            }
        }
        return queryBase;
    }

}

