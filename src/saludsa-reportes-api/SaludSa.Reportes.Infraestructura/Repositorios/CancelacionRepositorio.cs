using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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
/// Implementación del repositorio de cancelaciones usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class CancelacionRepositorio : ICancelacionRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<CancelacionRepositorio> _logger;
    private readonly IMapper _mapper;

    public CancelacionRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<CancelacionRepositorio> logger,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ReporteCancelacionesFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default)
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

            return new ReporteCancelacionesFiltrosDto(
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

    public async Task<(List<ReporteCancelacionesItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesAsync(
        ReporteCancelacionesConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosCancelaciones(context, request.FechaDesde, request.FechaHasta,
                request.GruposProducto, request.Productos, request.Planes, request.Sponsors, request.Vendedores,
                request.TipoReporte, request.FiltrosDinamicos);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(c => c.FechaRegistro)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteCancelacionesItemDto>>(resultados);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar cancelaciones: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<ReporteCancelacionesItemDto>> ConsultarCancelacionesParaExportarAsync(
        ReporteCancelacionesExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosCancelaciones(context, request.FechaDesde, request.FechaHasta,
                request.GruposProducto, request.Productos, request.Planes, request.Sponsors, request.Vendedores,
                request.TipoReporte, request.FiltrosDinamicos);

            var resultados = await query
                .OrderByDescending(c => c.FechaRegistro)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteCancelacionesItemDto>>(resultados);

            return datos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar cancelaciones para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de cancelaciones.
    /// Esto evita la duplicación de código entre la consulta paginada y la de exportación.
    /// 
    /// REGLA: Si algún campo de filtro llega en null, ese filtro NO se aplica.
    /// </summary>
    private IQueryable<HechoCancelacion> AplicarFiltrosCancelaciones(
        ReportesDbContext context,
        string fechaDesdeStr,
        string fechaHastaStr,
        List<string>? gruposProducto,
        List<string>? productos,
        List<string>? planes,
        List<string>? sponsors,
        List<string>? vendedores,
        int? tipoReporte,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        var fechaDesde = Formato.StringToDateTime(fechaDesdeStr)
            ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        var fechaHasta = Formato.StringToDateTime(fechaHastaStr)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        // Optimización: AsNoTracking() para consultas de solo lectura (mejora performance)
        var query = context.HechosCancelaciones.AsNoTracking().AsQueryable();

        var fechaHastaExclusiva = fechaHasta.AddDays(1);
        query = query.Where(c => c.FechaRegistro >= fechaDesde && c.FechaRegistro < fechaHastaExclusiva);

        // Filtro por tipo de cancelación (1=Automáticas, 2=Retenidas, null/ambos=Consolidado)
        if (tipoReporte.HasValue)
        {
            query = query.Where(c => c.IdTipoCancelacion == tipoReporte.Value);
        }

        // Filtro por grupos de producto
        if (gruposProducto != null && gruposProducto.Any())
        {
            var idsValidos = gruposProducto
                .Where(g => !string.IsNullOrWhiteSpace(g) && short.TryParse(g, out _))
                .Select(g => short.Parse(g))
                .ToList();

            if (idsValidos.Any())
            {
                query = query.Where(c => c.IdGrupoProducto != null && idsValidos.Contains(c.IdGrupoProducto.Value));
            }
        }

        // Filtro por productos
        if (productos != null && productos.Any())
        {
            var idsValidos = productos
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();

            if (idsValidos.Any())
            {
                query = query.Where(c => c.IdProducto != null && idsValidos.Contains(c.IdProducto.Value));
            }
        }

        // Filtro por planes
        if (planes != null && planes.Any())
        {
            var idsValidos = planes
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();

            if (idsValidos.Any())
            {
                query = query.Where(c => c.IdPlanProducto != null && idsValidos.Contains(c.IdPlanProducto.Value));
            }
        }

        // Filtro por sponsors (ID_SPONSOR)
        if (sponsors != null && sponsors.Any())
        {
            var idsValidos = sponsors
                .Where(s => !string.IsNullOrWhiteSpace(s) && short.TryParse(s, out _))
                .Select(s => short.Parse(s))
                .ToList();

            if (idsValidos.Any())
            {
                query = query.Where(c => c.IdSponsor != null && idsValidos.Contains(c.IdSponsor.Value));
            }
        }

        // Filtro por vendedores
        if (vendedores != null && vendedores.Any())
        {
            var idsValidos = vendedores
                .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
                .Select(v => short.Parse(v))
                .ToList();

            if (idsValidos.Any())
            {
                query = query.Where(c => c.IdVendedor != null && idsValidos.Contains(c.IdVendedor.Value));
            }
        }

        // Filtro por zonificación dinámica (ID_JSON)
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
                query = query.Where(c => c.IdJson != null && EF.Functions.Like(c.IdJson, pattern));
            }
        }

        return query;
    }
}

