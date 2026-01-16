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
/// Implementación del repositorio de ventas y desempeño usando Entity Framework Core con Microsoft Fabric
/// Usa la tabla/vista pre-agregada sl_rp_metricas_ventas_ejecutivo que contiene todas las métricas pre-calculadas
/// </summary>
public class VentasDesempenoRepositorio : IVentasDesempenoRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    public VentasDesempenoRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ReporteVentasDesempenoFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sponsors = new List<SponsorFiltroDto>();
            var tiposProducto = new List<TipoProductoFiltroDto>();
            var productos = new List<ProductoFiltroDto>();
            var planes = new List<PlanFiltroDto>();

            return new ReporteVentasDesempenoFiltrosDto(
                Sponsors: sponsors,
                TiposProducto: tiposProducto,
                Productos: productos,
                Planes: planes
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

    public async Task<(List<ReporteVentasDesempenoItemDto> Datos, int TotalRegistros)> ConsultarVentasDesempenoAsync(
        ReporteVentasDesempenoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            return await ConsultarMetricasVentasEjecutivoAsync(
                context,
                request,
                pagina,
                tamanoPagina,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas y desempeño",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Consulta usando la tabla/vista pre-agregada sl_rp_metricas_ventas_ejecutivo
    /// Esta tabla tiene todas las métricas pre-calculadas, incluyendo COBROS_PERIODOS_ANTERIORES
    /// </summary>
    private static async Task<(List<ReporteVentasDesempenoItemDto> Datos, int TotalRegistros)> ConsultarMetricasVentasEjecutivoAsync(
        ReportesDbContext context,
        ReporteVentasDesempenoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
            ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var fechaHastaExclusiva = fechaHasta.AddDays(1);

        // Optimización: AsNoTracking() para consultas de solo lectura (mejora performance)
        // Usar FECHA_VIGENCIA como campo de filtro (según el query del usuario)
        var query = context.MetricasVentasEjecutivo.AsNoTracking().AsQueryable()
            .Where(mv => mv.FechaVigencia >= fechaDesde && mv.FechaVigencia < fechaHastaExclusiva);

        // Aplicar filtros
        if (request.Productos != null && request.Productos.Count > 0)
        {
            var idsValidos = request.Productos
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Count > 0)
            {
                query = query.Where(mv => mv.IdProducto != null && idsValidos.Contains(mv.IdProducto.Value));
            }
        }

        if (request.Planes != null && request.Planes.Count > 0)
        {
            var idsValidos = request.Planes
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Count > 0)
            {
                query = query.Where(mv => mv.IdPlanProducto != null && idsValidos.Contains(mv.IdPlanProducto.Value));
            }
        }

        if (request.Sponsors != null && request.Sponsors.Count > 0)
        {
            var sponsorIds = request.Sponsors
                .Where(s => int.TryParse(s, out _))
                .Select(int.Parse)
                .ToList();

            if (sponsorIds.Count > 0)
            {
                query = query.Where(mv => mv.IdSponsor != null && sponsorIds.Contains(mv.IdSponsor.Value));
            }
        }

        if (request.Vendedores != null && request.Vendedores.Count > 0)
        {
            var itemsValidos = request.Vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
            if (itemsValidos.Count > 0)
            {
                query = query.Where(mv => mv.IdentificacionVendedor != null && itemsValidos.Contains(mv.IdentificacionVendedor));
            }
        }

        // Aplicar filtros dinámicos (zonificación)
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Count > 0)
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    query = query.Where(mv => mv.IdJson != null && EF.Functions.Like(mv.IdJson, pattern));
                }
            }
        }

        // OPTIMIZACIÓN: Contar total usando helper centralizado
        var queryParaContar = query
            .GroupBy(mv => new
            {
                mv.IdentificacionVendedor,
                mv.NombreVendedor,
                mv.CargoVendedor,
                IdJson = mv.IdJson ?? string.Empty
            });
        
        var totalRegistros = await queryParaContar.CountOptimizadoAsync(cancellationToken);

        // OPTIMIZACIÓN: Agrupar, ordenar y paginar en SQL (solo traer los datos necesarios)
        // Ordenar por NombreVendedor en SQL (no podemos ordenar por zonificación porque requiere parsear JSON)
        var resultadosAgregados = await query
            .GroupBy(mv => new
            {
                mv.IdentificacionVendedor,
                mv.NombreVendedor,
                mv.CargoVendedor,
                IdJson = mv.IdJson ?? string.Empty,
                DescripcionJson = mv.DescripcionJson ?? string.Empty
            })
            .Select(g => new
            {
                g.Key.IdentificacionVendedor,
                g.Key.NombreVendedor,
                g.Key.CargoVendedor,
                g.Key.DescripcionJson,
                Vendidos = g.Sum(mv => mv.Vendidos ?? 0L),
                Cobrados = g.Sum(mv => mv.Cobrados ?? 0L),
                NoCobrados = g.Sum(mv => mv.NoCobrados ?? 0L),
                Anulados = g.Sum(mv => mv.Anulados ?? 0L),
                CobrosPeriodosAnteriores = g.Sum(mv => mv.CobrosPeriodosAnteriores ?? 0L)
            })
            .OrderBy(r => r.NombreVendedor ?? string.Empty) // Ordenar en SQL
            .Skip((pagina - 1) * tamanoPagina) // Paginar en SQL
            .Take(tamanoPagina) // Paginar en SQL
            .ToListAsync(cancellationToken);

        // OPTIMIZACIÓN: Parsear DESCRIPCION_JSON y agregar campos dinámicos
        // Ordenar por nombre de vendedor (ya no podemos ordenar por zonificación porque son campos dinámicos)
        var resultados = resultadosAgregados
            .Select(r =>
            {
                var dto = new ReporteVentasDesempenoItemDto
                {
                    IdentificacionVendedor = r.IdentificacionVendedor ?? string.Empty,
                    NombreVendedor = r.NombreVendedor ?? string.Empty,
                    CargoVendedor = r.CargoVendedor ?? string.Empty,
                    Vendidos = (int)r.Vendidos,
                    Cobrados = (int)r.Cobrados,
                    NoCobrados = (int)r.NoCobrados,
                    Anulados = (int)r.Anulados,
                    CobrosPeriodosAnteriores = (int)r.CobrosPeriodosAnteriores
                };

                // Parsear DESCRIPCION_JSON y agregar campos dinámicos
                if (!string.IsNullOrWhiteSpace(r.DescripcionJson))
                {
                    dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(r.DescripcionJson, null);
                }

                return dto;
            })
            .OrderBy(r => r.NombreVendedor)
            .ToList();

        return (resultados, totalRegistros);
    }

    public async Task<List<ReporteVentasDesempenoItemDto>> ConsultarVentasDesempenoParaExportarAsync(
        ReporteVentasDesempenoExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Convertir a request de consulta para reutilizar la lógica
            var consultaRequest = new ReporteVentasDesempenoConsultaRequest(
                FechaDesde: request.FechaDesde,
                FechaHasta: request.FechaHasta,
                Productos: request.Productos,
                Planes: request.Planes,
                Sponsors: request.Sponsors,
                Vendedores: request.Vendedores
            )
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            // OPTIMIZACIÓN: Método específico optimizado para obtener todos los resultados sin paginación
            return await ConsultarTodosLosResultadosOptimizadoAsync(
                context,
                consultaRequest,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas y desempeño para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Consulta optimizada para obtener TODOS los resultados sin paginación.
    /// Optimizado para exportación o visualización completa.
    /// </summary>
    private static async Task<List<ReporteVentasDesempenoItemDto>> ConsultarTodosLosResultadosOptimizadoAsync(
        ReportesDbContext context,
        ReporteVentasDesempenoConsultaRequest request,
        CancellationToken cancellationToken)
    {
        var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
            ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var fechaHastaExclusiva = fechaHasta.AddDays(1);

        // Optimización: AsNoTracking() para consultas de solo lectura (mejora performance)
        // Usar FECHA_VIGENCIA como campo de filtro
        var query = context.MetricasVentasEjecutivo.AsNoTracking().AsQueryable()
            .Where(mv => mv.FechaVigencia >= fechaDesde && mv.FechaVigencia < fechaHastaExclusiva);

        // Aplicar filtros (misma lógica que el método paginado)
        if (request.Productos != null && request.Productos.Count > 0)
        {
            var idsValidos = request.Productos
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Count > 0)
            {
                query = query.Where(mv => mv.IdProducto != null && idsValidos.Contains(mv.IdProducto.Value));
            }
        }

        if (request.Planes != null && request.Planes.Count > 0)
        {
            var idsValidos = request.Planes
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Count > 0)
            {
                query = query.Where(mv => mv.IdPlanProducto != null && idsValidos.Contains(mv.IdPlanProducto.Value));
            }
        }

        if (request.Sponsors != null && request.Sponsors.Count > 0)
        {
            var sponsorIds = request.Sponsors
                .Where(s => int.TryParse(s, out _))
                .Select(int.Parse)
                .ToList();

            if (sponsorIds.Count > 0)
            {
                query = query.Where(mv => mv.IdSponsor != null && sponsorIds.Contains(mv.IdSponsor.Value));
            }
        }

        if (request.Vendedores != null && request.Vendedores.Count > 0)
        {
            var itemsValidos = request.Vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
            if (itemsValidos.Count > 0)
            {
                query = query.Where(mv => mv.IdentificacionVendedor != null && itemsValidos.Contains(mv.IdentificacionVendedor));
            }
        }

        // Aplicar filtros dinámicos (zonificación)
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Count > 0)
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
                if (pattern != null)
                {
                    query = query.Where(mv => mv.IdJson != null && EF.Functions.Like(mv.IdJson, pattern));
                }
            }
        }

        // OPTIMIZACIÓN: Agrupar y ordenar en SQL, traer todos los resultados de una vez
        // Ordenar por NombreVendedor en SQL para mejor rendimiento
        var resultadosAgregados = await query
            .GroupBy(mv => new
            {
                mv.IdentificacionVendedor,
                mv.NombreVendedor,
                mv.CargoVendedor,
                IdJson = mv.IdJson ?? string.Empty,
                DescripcionJson = mv.DescripcionJson ?? string.Empty
            })
            .Select(g => new
            {
                g.Key.IdentificacionVendedor,
                g.Key.NombreVendedor,
                g.Key.CargoVendedor,
                g.Key.DescripcionJson,
                Vendidos = g.Sum(mv => mv.Vendidos ?? 0L),
                Cobrados = g.Sum(mv => mv.Cobrados ?? 0L),
                NoCobrados = g.Sum(mv => mv.NoCobrados ?? 0L),
                Anulados = g.Sum(mv => mv.Anulados ?? 0L),
                CobrosPeriodosAnteriores = g.Sum(mv => mv.CobrosPeriodosAnteriores ?? 0L)
            })
            .OrderBy(r => r.NombreVendedor ?? string.Empty) // Ordenar en SQL
            .ToListAsync(cancellationToken);

        // OPTIMIZACIÓN: Parsear DESCRIPCION_JSON y agregar campos dinámicos
        // Ordenar por nombre de vendedor (ya no podemos ordenar por zonificación porque son campos dinámicos)
        var resultados = resultadosAgregados
            .Select(r =>
            {
                var dto = new ReporteVentasDesempenoItemDto
                {
                    IdentificacionVendedor = r.IdentificacionVendedor ?? string.Empty,
                    NombreVendedor = r.NombreVendedor ?? string.Empty,
                    CargoVendedor = r.CargoVendedor ?? string.Empty,
                    Vendidos = (int)r.Vendidos,
                    Cobrados = (int)r.Cobrados,
                    NoCobrados = (int)r.NoCobrados,
                    Anulados = (int)r.Anulados,
                    CobrosPeriodosAnteriores = (int)r.CobrosPeriodosAnteriores
                };

                // Parsear DESCRIPCION_JSON y agregar campos dinámicos
                if (!string.IsNullOrWhiteSpace(r.DescripcionJson))
                {
                    dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(r.DescripcionJson, null);
                }

                return dto;
            })
            .OrderBy(r => r.NombreVendedor)
            .ToList();

        return resultados;
    }
}

