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
/// Implementación del repositorio de Liquidación Distribución de Primas (sl_rp_liquidacion_distribucion_primas).
/// Usa Entity Framework (LINQ) con GroupBy sobre la entidad mapeada; ya no usa FromSqlRaw.
/// </summary>
public class LiquidacionDistribucionPrimasRepositorio : ILiquidacionDistribucionPrimasRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    /// <param name="dbContextFactory">Factoría del contexto de base de datos</param>
    /// <param name="loggerEventGrid">Logger para eventos y excepciones</param>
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
            var offset = (pagina - 1) * tamanoPagina;

            var queryAgrupada = context.LiquidacionDistribucionPrimas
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
                .Select(g => new ReporteLiquidacionDistribucionPrimasItemDto
                {
                    FechaAnioMes = g.Key.FechaAnioMes,
                    IdPlanProducto = g.Key.IdPlanProducto,
                    Sponsor = g.Key.Sponsor,
                    MontoTotal = g.Sum(x => x.MontoAsignado),
                    IdJson = g.Key.IdJson,
                    DescripcionJson = g.Key.DescripcionJson
                });

            var totalRegistros = await queryAgrupada.CountAsync(cancellationToken);

            var datos = await queryAgrupada
                .OrderByDescending(x => x.MontoTotal)
                .Skip(offset)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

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

            var resultados = await context.LiquidacionDistribucionPrimas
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
                .Select(g => new ReporteLiquidacionDistribucionPrimasItemDto
                {
                    FechaAnioMes = g.Key.FechaAnioMes,
                    IdPlanProducto = g.Key.IdPlanProducto,
                    Sponsor = g.Key.Sponsor,
                    MontoTotal = g.Sum(x => x.MontoAsignado),
                    IdJson = g.Key.IdJson,
                    DescripcionJson = g.Key.DescripcionJson
                })
                .OrderByDescending(x => x.MontoTotal)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación distribución primas", ex);
            throw new ErrorOperacionException("Error al exportar liquidación distribución primas", ex);
        }
    }
}
