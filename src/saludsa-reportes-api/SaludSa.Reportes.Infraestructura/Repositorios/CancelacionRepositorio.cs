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
/// Implementación del repositorio de cancelaciones usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class CancelacionRepositorio : ICancelacionRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    public CancelacionRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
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
            _loggerEventGrid.Error(
                "Error al consultar cancelaciones",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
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
            _loggerEventGrid.Error(
                "Error al consultar cancelaciones para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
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
        if (gruposProducto != null && gruposProducto.Count > 0)
        {
            var idsValidos = gruposProducto
                .Where(g => !string.IsNullOrWhiteSpace(g) && short.TryParse(g, out _))
                .Select(g => short.Parse(g))
                .ToList();

            if (idsValidos.Count > 0)
            {
                query = query.Where(c => c.IdGrupoProducto != null && idsValidos.Contains(c.IdGrupoProducto.Value));
            }
        }

        // Filtro por productos
        if (productos != null && productos.Count > 0)
        {
            var idsValidos = productos
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();

            if (idsValidos.Count > 0)
            {
                query = query.Where(c => c.IdProducto != null && idsValidos.Contains(c.IdProducto.Value));
            }
        }

        // Filtro por planes
        if (planes != null && planes.Count > 0)
        {
            var idsValidos = planes
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();

            if (idsValidos.Count > 0)
            {
                query = query.Where(c => c.IdPlanProducto != null && idsValidos.Contains(c.IdPlanProducto.Value));
            }
        }

        // Filtro por sponsors (ID_SPONSOR)
        if (sponsors != null && sponsors.Count > 0)
        {
            var idsValidos = sponsors
                .Where(s => !string.IsNullOrWhiteSpace(s) && short.TryParse(s, out _))
                .Select(s => short.Parse(s))
                .ToList();

            if (idsValidos.Count > 0)
            {
                query = query.Where(c => c.IdSponsor != null && idsValidos.Contains(c.IdSponsor.Value));
            }
        }

        // Filtro por vendedores
        if (vendedores != null && vendedores.Count > 0)
        {
            var idsValidos = vendedores
                .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
                .Select(v => short.Parse(v))
                .ToList();

            if (idsValidos.Count > 0)
            {
                query = query.Where(c => c.IdVendedor != null && idsValidos.Contains(c.IdVendedor.Value));
            }
        }

        // Filtro por zonificación dinámica (ID_JSON)
        if (filtrosDinamicos != null && filtrosDinamicos.Count > 0)
        {
            foreach (var filtro in filtrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    query = query.Where(c => c.IdJson != null && EF.Functions.Like(c.IdJson, pattern));
                }
            }
        }

        return query;
    }
}

