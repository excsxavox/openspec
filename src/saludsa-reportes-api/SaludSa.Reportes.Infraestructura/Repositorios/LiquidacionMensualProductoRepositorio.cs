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
/// Implementación del repositorio de Liquidación Mensual por Producto (sl_rp_liquidacion_mensual_producto).
/// </summary>
public class LiquidacionMensualProductoRepositorio : ILiquidacionMensualProductoRepositorio
{
    private const string SqlBase = @"
SELECT
  FECHA_ANIO_MES,
  SPONSOR,
  PRODUCTO,
  MONTO_TOTAL,
  NUMERO_PAGOS,
  TARIFA_VIGENTE,
  ID_JSON,
  DESCRIPCION_JSON
FROM sl_rp_liquidacion_mensual_producto
WHERE FECHA_ANIO_MES = {0}
ORDER BY FECHA_ANIO_MES";

    private const string SqlCount = @"
SELECT COUNT(*) AS [Value]
FROM sl_rp_liquidacion_mensual_producto
WHERE FECHA_ANIO_MES = {0}";

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionMensualProductoRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<ReporteLiquidacionMensualProductoItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionMensualProductoAsync(
        ReporteLiquidacionMensualProductoConsultaRequest request,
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
            var resultados = await context.Set<LiquidacionMensualProductoRow>()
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
            _loggerEventGrid.Error("Error al consultar liquidación mensual producto", ex);
            throw new ErrorOperacionException("Error al consultar liquidación mensual producto", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ReporteLiquidacionMensualProductoItemDto>> ConsultarLiquidacionMensualProductoParaExportarAsync(
        ReporteLiquidacionMensualProductoExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var fechaAnioMes = request.FechaAnioMes ?? string.Empty;

            var resultados = await context.Set<LiquidacionMensualProductoRow>()
                .FromSqlRaw(SqlBase, fechaAnioMes)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return resultados.Select(MapearAItemDto).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación mensual producto", ex);
            throw new ErrorOperacionException("Error al exportar liquidación mensual producto", ex);
        }
    }

    private static ReporteLiquidacionMensualProductoItemDto MapearAItemDto(LiquidacionMensualProductoRow r)
    {
        return new ReporteLiquidacionMensualProductoItemDto
        {
            FechaAnioMes = r.FechaAnioMes,
            Sponsor = r.Sponsor,
            Producto = r.Producto,
            MontoTotal = r.MontoTotal,
            NumeroPagos = r.NumeroPagos.HasValue ? (decimal?)r.NumeroPagos.Value : null,
            TarifaVigente = r.TarifaVigente,
            IdJson = r.IdJson,
            DescripcionJson = r.DescripcionJson
        };
    }
}
