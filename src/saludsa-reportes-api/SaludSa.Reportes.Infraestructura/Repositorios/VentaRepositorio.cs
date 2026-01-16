using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq.Dynamic.Core;
using System.Linq.Dynamic.Core.CustomTypeProviders;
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
/// Implementación del repositorio de ventas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class VentaRepositorio : IVentaRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    public VentaRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<(List<ReporteVentasItemDto> Datos, int TotalRegistros)> ConsultarVentasAsync(
        ReporteVentasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosVentas(context, request.FechaDesde, request.FechaHasta, 
                request.Productos, request.Planes, request.Sponsors, request.Vendedores, request.FiltrosDinamicos);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(dv => dv.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteVentasItemDto>>(resultados);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ReporteVentasItemDto>> ConsultarVentasParaExportarAsync(
        ReporteVentasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosVentas(context, request.FechaDesde, request.FechaHasta, 
                request.Productos, request.Planes, request.Sponsors, request.Vendedores, request.FiltrosDinamicos);

            var resultados = await query
                .OrderByDescending(dv => dv.FechaVenta)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteVentasItemDto>>(resultados);

            return datos;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de ventas.
    /// Esto evita la duplicación de código entre la consulta paginada y la de exportación.
    /// 
    /// REGLA: Si algún campo de filtro llega en null, ese filtro NO se aplica.
    /// </summary>
    private IQueryable<DetalleVenta> AplicarFiltrosVentas(
        ReportesDbContext context,
        string fechaDesdeStr,
        string fechaHastaStr,
        List<string>? productos,
        List<string>? planes,
        List<string>? sponsors,
        List<string>? vendedores,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        var fechaDesde = Formato.StringToDateTime(fechaDesdeStr) 
            ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        var fechaHasta = Formato.StringToDateTime(fechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var query = context.DetalleVentas.AsNoTracking().AsQueryable();
        query = AplicarFiltroFechaVentas(query, fechaDesde, fechaHasta);
        query = AplicarFiltroProductosVentas(query, productos);
        query = AplicarFiltroPlanesVentas(query, planes);
        query = AplicarFiltroSponsorsVentas(query, sponsors);
        query = AplicarFiltroVendedoresVentas(query, vendedores);
        query = AplicarFiltrosDinamicosVentas(query, filtrosDinamicos);

        return query;
    }

    private static IQueryable<DetalleVenta> AplicarFiltroFechaVentas(
        IQueryable<DetalleVenta> query,
        DateTime fechaDesde,
        DateTime fechaHasta)
    {
        var fechaHastaExclusiva = fechaHasta.AddDays(1);
        return query.Where(dv => dv.FechaVenta >= fechaDesde && dv.FechaVenta < fechaHastaExclusiva);
    }

    private static IQueryable<DetalleVenta> AplicarFiltroProductosVentas(
        IQueryable<DetalleVenta> query,
        List<string>? productos)
    {
        var idsValidos = ParsearIdsInt(productos);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dv => dv.IdProducto != null && idsValidos.Contains(dv.IdProducto.Value));
    }

    private static IQueryable<DetalleVenta> AplicarFiltroPlanesVentas(
        IQueryable<DetalleVenta> query,
        List<string>? planes)
    {
        var idsValidos = ParsearIdsInt(planes);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dv => dv.IdPlan != null && idsValidos.Contains(dv.IdPlan.Value));
    }

    private static IQueryable<DetalleVenta> AplicarFiltroSponsorsVentas(
        IQueryable<DetalleVenta> query,
        List<string>? sponsors)
    {
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dv => dv.IdSponsor != null && idsValidos.Contains(dv.IdSponsor.Value));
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

    private static IQueryable<DetalleVenta> AplicarFiltroVendedoresVentas(
        IQueryable<DetalleVenta> query,
        List<string>? vendedores)
    {
        if (vendedores == null || vendedores.Count == 0)
            return query;

        var itemsValidos = vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
        if (itemsValidos.Count == 0)
            return query;

        return query.Where(dv => dv.IdentificacionVendedor != null && itemsValidos.Contains(dv.IdentificacionVendedor));
    }

    private static IQueryable<DetalleVenta> AplicarFiltrosDinamicosVentas(
        IQueryable<DetalleVenta> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                query = query.Where(dv => dv.IdJson != null && EF.Functions.Like(dv.IdJson, pattern));
            }
        }

        return query;
    }

    /// <summary>
    /// Proveedor de tipos personalizado para Dynamic LINQ (mantenido para otros posibles usos dinámicos)
    /// </summary>
    private sealed class EfDynamicLinqCustomTypeProvider : DefaultDynamicLinqCustomTypeProvider
    {
        public override HashSet<Type> GetCustomTypes()
        {
            var types = base.GetCustomTypes();
            types.Add(typeof(EF));
            return types;
        }
    }

}
