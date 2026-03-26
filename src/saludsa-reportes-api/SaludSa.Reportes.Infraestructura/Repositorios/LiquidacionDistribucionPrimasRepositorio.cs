using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Liquidación Distribución de Primas (sl_rp_liquidacion_distribucion_primas con GROUP BY).
/// Usa Entity Framework (LINQ) sobre la entidad mapeada.
/// </summary>
public class LiquidacionDistribucionPrimasRepositorio : ILiquidacionDistribucionPrimasRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionDistribucionPrimasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<ReporteLiquidacionDistribucionPrimasItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionDistribucionPrimasAsync(
        ReporteLiquidacionDistribucionPrimasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var fechaAnioMes = request.FechaAnioMes ?? string.Empty;

            var query = context.LiquidacionDistribucionPrimasBase
                .AsNoTracking()
                .Where(r => r.FechaAnioMes == fechaAnioMes)
                .GroupBy(r => new
                {
                    r.FechaAnioMes,
                    r.IdPlanProducto,
                    r.Sponsor,
                    r.IdJson,
                    r.DescripcionJson
                })
                .Select(g => new LiquidacionDistribucionPrimasRow
                {
                    FechaAnioMes = g.Key.FechaAnioMes,
                    IdPlanProducto = g.Key.IdPlanProducto,
                    Sponsor = g.Key.Sponsor,
                    MontoTotal = g.Sum(x => x.MontoAsignado),
                    IdJson = g.Key.IdJson,
                    DescripcionJson = g.Key.DescripcionJson
                })
                .OrderByDescending(r => r.MontoTotal);

            var totalRegistros = await query.CountAsync(cancellationToken);

            var resultados = await query
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = resultados.Select(MapearAItemDto).ToList();
            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación distribución primas", ex);
            throw new ErrorOperacionException("Error al consultar liquidación distribución primas", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ReporteLiquidacionDistribucionPrimasItemDto>> ConsultarLiquidacionDistribucionPrimasParaExportarAsync(
        ReporteLiquidacionDistribucionPrimasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var fechaAnioMes = request.FechaAnioMes ?? string.Empty;

            var resultados = await context.LiquidacionDistribucionPrimasBase
                .AsNoTracking()
                .Where(r => r.FechaAnioMes == fechaAnioMes)
                .GroupBy(r => new
                {
                    r.FechaAnioMes,
                    r.IdPlanProducto,
                    r.Sponsor,
                    r.IdJson,
                    r.DescripcionJson
                })
                .Select(g => new LiquidacionDistribucionPrimasRow
                {
                    FechaAnioMes = g.Key.FechaAnioMes,
                    IdPlanProducto = g.Key.IdPlanProducto,
                    Sponsor = g.Key.Sponsor,
                    MontoTotal = g.Sum(x => x.MontoAsignado),
                    IdJson = g.Key.IdJson,
                    DescripcionJson = g.Key.DescripcionJson
                })
                .OrderByDescending(r => r.MontoTotal)
                .ToListAsync(cancellationToken);

            return resultados.Select(MapearAItemDto).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación distribución primas", ex);
            throw new ErrorOperacionException("Error al exportar liquidación distribución primas", ex);
        }
    }

    private static ReporteLiquidacionDistribucionPrimasItemDto MapearAItemDto(LiquidacionDistribucionPrimasRow r)
    {
        return new ReporteLiquidacionDistribucionPrimasItemDto
        {
            FechaAnioMes = r.FechaAnioMes,
            IdPlanProducto = r.IdPlanProducto,
            Sponsor = r.Sponsor,
            MontoTotal = r.MontoTotal,
            IdJson = r.IdJson,
            DescripcionJson = r.DescripcionJson
        };
    }
}
