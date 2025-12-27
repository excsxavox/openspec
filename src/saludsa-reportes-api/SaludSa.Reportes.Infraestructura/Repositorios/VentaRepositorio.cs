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
            _logger.LogInformation("Obteniendo filtros para Reporte de Ventas");

            // Por ahora retornamos listas vacías, se implementará cuando se definan las tablas de filtros
            var sponsors = new List<SponsorFiltroDto>();
            var tiposProducto = new List<TipoProductoFiltroDto>();
            var productos = new List<ProductoFiltroDto>();
            var planes = new List<PlanFiltroDto>();
            var agencias = new List<AgenciaFiltroDto>();
            var ciudades = new List<CiudadFiltroDto>();
            var provincias = new List<ProvinciaFiltroDto>();

            _logger.LogInformation("Filtros obtenidos exitosamente");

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
            _logger.LogInformation(
                "Consultando ventas - Página: {Pagina}, Tamaño: {TamanoPagina}, FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}",
                pagina, tamanoPagina, request.FechaDesde, request.FechaHasta);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Obtener consulta base filtrada
            var query = AplicarFiltrosVentas(context, request.FechaDesde, request.FechaHasta, 
                request.Productos, request.Planes, request.Sponsors, request.Vendedores, request.FiltrosDinamicos);

            // Contar total antes de paginación
            var totalRegistros = await query.CountAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(dv => dv.CmpFechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            // Mapear a DTO usando AutoMapper (mapeo automático por nombre + conversión de fechas)
            var datos = _mapper.Map<List<ReporteVentasItemDto>>(resultados);

            _logger.LogInformation("Consulta completada. Registros encontrados: {Total}", totalRegistros);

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
            _logger.LogInformation("Consultando ventas para exportar - FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}",
                request.FechaDesde, request.FechaHasta);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Obtener consulta base filtrada
            var query = AplicarFiltrosVentas(context, request.FechaDesde, request.FechaHasta, 
                request.Productos, request.Planes, request.Sponsors, request.Vendedores, request.FiltrosDinamicos);

            // Obtener todos los datos ordenados (sin paginación para exportación)
            var resultados = await query
                .OrderByDescending(dv => dv.CmpFechaVenta)
                .ToListAsync(cancellationToken);

            // Mapear a DTO usando AutoMapper (mapeo automático por nombre + conversión de fechas)
            var datos = _mapper.Map<List<ReporteVentasItemDto>>(resultados);

            _logger.LogInformation("Consulta para exportar completada. Registros encontrados: {Total}", datos.Count);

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
        // ====================================================================================
        // 1. FILTROS ESTÁTICOS
        // ====================================================================================
        
        // Convertir fechas string a DateTime
        var fechaDesde = Formato.StringToDateTime(fechaDesdeStr) 
            ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        var fechaHasta = Formato.StringToDateTime(fechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        // Construir consulta base con Entity Framework LINQ
        var query = context.DetalleVentas.AsQueryable();

        // Filtro de fechas (FechaHasta es exclusiva, se suma 1 día para incluir todo el día hasta las 23:59:59)
        var fechaHastaExclusiva = fechaHasta.AddDays(1);
        query = query.Where(dv => dv.FechaActivacionPlan >= fechaDesde && dv.FechaActivacionPlan < fechaHastaExclusiva);

        // ====================================================================================
        // REGLA: Si el filtro es null, NO se aplica
        // ====================================================================================
        
        // Filtro de Productos: Solo se aplica si productos != null y tiene elementos válidos
        if (productos != null && productos.Any())
        {
            // Convertir los strings a int para filtrar por ID_PRODUCTO
            var idsValidos = productos
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Any())
            {
                query = query.Where(dv => dv.IdProducto != null && idsValidos.Contains(dv.IdProducto.Value));
            }
        }
        // Si productos es null, el filtro NO se aplica (se omite)

        // Filtro de Planes: Solo se aplica si planes != null y tiene elementos válidos
        if (planes != null && planes.Any())
        {
            // Convertir los strings a int para filtrar por ID_PLAN_PRODUCTO
            var idsValidos = planes
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Any())
            {
                query = query.Where(dv => dv.IdPlanProducto != null && idsValidos.Contains(dv.IdPlanProducto.Value));
            }
        }
        // Si planes es null, el filtro NO se aplica (se omite)

        // Filtro de Sponsors: Solo se aplica si sponsors != null y tiene elementos válidos
        if (sponsors != null && sponsors.Any())
        {
            var itemsValidos = sponsors.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (itemsValidos.Any())
            {
                query = query.Where(dv => dv.Sponsor != null && itemsValidos.Contains(dv.Sponsor));
            }
        }
        // Si sponsors es null, el filtro NO se aplica (se omite)

        // Filtro de Vendedores: Solo se aplica si vendedores != null y tiene elementos válidos
        if (vendedores != null && vendedores.Any())
        {
            var itemsValidos = vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
            if (itemsValidos.Any())
            {
                query = query.Where(dv => dv.IdentificacionVendedor != null && itemsValidos.Contains(dv.IdentificacionVendedor));
            }
        }
        // Si vendedores es null, el filtro NO se aplica (se omite)

        // ====================================================================================
        // 2. FILTROS DINÁMICOS
        // ====================================================================================
        // REGLA: Si filtrosDinamicos es null o un valor dentro del diccionario es null, NO se aplica
        if (filtrosDinamicos != null && filtrosDinamicos.Any())
        {
            foreach (var filtro in filtrosDinamicos)
            {
                var key = filtro.Key;
                var jsonElement = filtro.Value;

                // Ignorar si la clave está vacía
                if (string.IsNullOrWhiteSpace(key)) continue;

                // Ignorar si el valor es null (JsonValueKind.Null)
                if (jsonElement.ValueKind == JsonValueKind.Null) continue;

                // Extraer el valor como string o raw text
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
                    // Si no se puede extraer el valor, ignorar este filtro
                    continue;
                }

                // Ignorar si el valor extraído es null o vacío
                if (string.IsNullOrWhiteSpace(value)) continue;

                // Aplicar el filtro dinámico usando LIKE en la columna JSON
                var pattern = $"%\"{key.Trim()}\":%\"{value}\"%";
                query = query.Where(dv => dv.IdJson != null && EF.Functions.Like(dv.IdJson, pattern));
            }
        }
        // Si filtrosDinamicos es null, el filtro NO se aplica (se omite)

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
