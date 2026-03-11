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
/// </summary>
public class LiquidacionDistribucionPrimasRepositorio : ILiquidacionDistribucionPrimasRepositorio
{
    private const string SqlBase = @"
SELECT
  FECHA_ANIO_MES,
  ID_PLAN_PRODUCTO,
  SPONSOR,
  SUM(MONTO_ASIGNADO) AS MONTO_TOTAL,
  ID_JSON,
  DESCRIPCION_JSON
FROM sl_rp_liquidacion_distribucion_primas
WHERE FECHA_ANIO_MES = {0}
GROUP BY FECHA_ANIO_MES, ID_PLAN_PRODUCTO, SPONSOR, ID_JSON, DESCRIPCION_JSON
ORDER BY MONTO_TOTAL DESC";

    private const string SqlCount = @"
SELECT COUNT(*) AS [Value]
FROM (
  SELECT FECHA_ANIO_MES, ID_PLAN_PRODUCTO, SPONSOR, ID_JSON, DESCRIPCION_JSON
  FROM sl_rp_liquidacion_distribucion_primas
  WHERE FECHA_ANIO_MES = {0}
  GROUP BY FECHA_ANIO_MES, ID_PLAN_PRODUCTO, SPONSOR, ID_JSON, DESCRIPCION_JSON
) t";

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
            var offset = (pagina - 1) * tamanoPagina;

            var sqlPaginado = SqlBase + " OFFSET {1} ROWS FETCH NEXT {2} ROWS ONLY";
            var resultados = await context.Set<LiquidacionDistribucionPrimasRow>()
                .FromSqlRaw(sqlPaginado, fechaAnioMes, offset, tamanoPagina)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var totalRegistros = await context.Database
                .SqlQueryRaw<int>(SqlCount, fechaAnioMes)
                .FirstOrDefaultAsync(cancellationToken);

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

            var resultados = await context.Set<LiquidacionDistribucionPrimasRow>()
                .FromSqlRaw(SqlBase, fechaAnioMes)
                .AsNoTracking()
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
