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
/// Usa Entity Framework (LINQ) sobre la entidad mapeada; ya no usa FromSqlRaw.
/// </summary>
public class LiquidacionMensualProductoRepositorio : ILiquidacionMensualProductoRepositorio
{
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

            var query = context.LiquidacionMensualProducto
                .AsNoTracking()
                .Where(r => r.FechaAnioMes == fechaAnioMes)
                .OrderBy(r => r.FechaAnioMes);

            var totalRegistros = await query.CountAsync(cancellationToken);

            var resultados = await query
                .Skip(offset)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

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

            var resultados = await context.LiquidacionMensualProducto
                .AsNoTracking()
                .Where(r => r.FechaAnioMes == fechaAnioMes)
                .OrderBy(r => r.FechaAnioMes)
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
