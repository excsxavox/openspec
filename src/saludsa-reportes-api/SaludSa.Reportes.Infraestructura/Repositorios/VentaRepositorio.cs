using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Dynamic.Core;
using System.Linq.Dynamic.Core.CustomTypeProviders;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de ventas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class VentaRepositorio : IVentaRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<VentaRepositorio> _logger;
    private readonly IMapper _mapper;

    public VentaRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<VentaRepositorio> logger,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ReporteVentasFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sponsors = new List<SponsorFiltroDto>();
            var tiposProducto = new List<TipoProductoFiltroDto>();
            var productos = new List<ProductoFiltroDto>();
            var planes = new List<PlanFiltroDto>();
            var agencias = new List<AgenciaFiltroDto>();
            var ciudades = new List<CiudadFiltroDto>();
            var provincias = new List<ProvinciaFiltroDto>();

            return new ReporteVentasFiltrosDto(
                Sponsors: sponsors,
                TiposProducto: tiposProducto,
                Productos: productos,
                Planes: planes,
                Agencias: agencias,
                Ciudades: ciudades,
                Provincias: provincias
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            throw;
        }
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
            _logger.LogError(ex, "Error al consultar ventas: {Mensaje}", ex.Message);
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
            _logger.LogError(ex, "Error al consultar ventas para exportar: {Mensaje}", ex.Message);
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

        // Optimización: AsNoTracking() para consultas de solo lectura (mejora performance)
        var query = context.DetalleVentas.AsNoTracking().AsQueryable();

        var fechaHastaExclusiva = fechaHasta.AddDays(1);
        query = query.Where(dv => dv.FechaVenta >= fechaDesde && dv.FechaVenta < fechaHastaExclusiva);

        if (productos != null && productos.Any())
        {
            var idsValidos = productos
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Any())
            {
                query = query.Where(dv => dv.IdProducto != null && idsValidos.Contains(dv.IdProducto.Value));
            }
        }

        if (planes != null && planes.Any())
        {
            var idsValidos = planes
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Any())
            {
                query = query.Where(dv => dv.IdPlan != null && idsValidos.Contains(dv.IdPlan.Value));
            }
        }

        if (sponsors != null && sponsors.Any())
        {
            var idsValidos = sponsors
                .Where(s => !string.IsNullOrWhiteSpace(s) && short.TryParse(s, out _))
                .Select(s => short.Parse(s))
                .ToList();

            if (idsValidos.Any())
            {
                query = query.Where(dv => dv.IdSponsor != null && idsValidos.Contains(dv.IdSponsor.Value));
            }
        }

        if (vendedores != null && vendedores.Any())
        {
            var itemsValidos = vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
            if (itemsValidos.Any())
            {
                query = query.Where(dv => dv.IdentificacionVendedor != null && itemsValidos.Contains(dv.IdentificacionVendedor));
            }
        }

        if (filtrosDinamicos != null && filtrosDinamicos.Any())
        {
            foreach (var filtro in filtrosDinamicos)
            {
                var key = filtro.Key;
                var jsonElement = filtro.Value;

                if (string.IsNullOrWhiteSpace(key)) continue;

                if (jsonElement.ValueKind == JsonValueKind.Null) continue;

                string? value = null;
                try
                {
                    if (jsonElement.ValueKind == JsonValueKind.String)
                    {
                        value = jsonElement.GetString();
                    }
                    else
                    {
                        value = jsonElement.GetRawText();
                    }
                }
                catch
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(value)) continue;

                var pattern = $"%\"{key.Trim()}\":%\"{value}\"%";
                query = query.Where(dv => dv.IdJson != null && EF.Functions.Like(dv.IdJson, pattern));
            }
        }

        return query;
    }

    /// <summary>
    /// Proveedor de tipos personalizado para Dynamic LINQ (mantenido para otros posibles usos dinámicos)
    /// </summary>
    private class EfDynamicLinqCustomTypeProvider : DefaultDynamicLinqCustomTypeProvider
    {
        public override HashSet<Type> GetCustomTypes()
        {
            var types = base.GetCustomTypes();
            types.Add(typeof(EF));
            return types;
        }
    }

}
