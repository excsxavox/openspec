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
/// Implementación del repositorio de Liquidación Resumen usando SQL directo sobre Fabric
/// (sl_rp_liquidacion_cabecera_resumen + sl_rp_liquidacion_pagos_mensuales + sl_rp_liquidacion_totales_devoluciones).
/// </summary>
public class LiquidacionResumenRepositorio : ILiquidacionResumenRepositorio
{
    private const string SqlBase = @"
SELECT
  c.FECHA_ANIO_MES,
  c.SPONSOR,
  c.PRODUCTO,
  c.PLANES_VENDIDO,
  c.COBROS_REALIZADOS,
  p.PRIMEROS_PAGOS,
  p.PAGOS_RECURRENTES,
  p.NO_COBRADOS,
  t.TOTAL_SD,
  t.DEVOLUCIONES,
  t.TOTAL_VENTAS,
  t.CMP_VALOR_NOTAS,
  c.ID_JSON,
  c.DESCRIPCION_JSON
FROM sl_rp_liquidacion_cabecera_resumen c
LEFT JOIN
(
  SELECT
    FECHA_ANIO_MES,
    ID_SPONSOR,
    ID_PLAN_PRODUCTO,
    SUM(CASE WHEN TIPO_PAGO = 'PRIMER_PAGO' THEN CANTIDAD ELSE 0 END) AS PRIMEROS_PAGOS,
    SUM(CASE WHEN TIPO_PAGO = 'PAGO_RECURRENTE' THEN CANTIDAD ELSE 0 END) AS PAGOS_RECURRENTES,
    SUM(CASE WHEN TIPO_PAGO = 'NO_COBRADO' THEN CANTIDAD ELSE 0 END) AS NO_COBRADOS
  FROM sl_rp_liquidacion_pagos_mensuales
  GROUP BY FECHA_ANIO_MES, ID_SPONSOR, ID_PLAN_PRODUCTO
) p ON c.FECHA_ANIO_MES = p.FECHA_ANIO_MES
  AND c.ID_SPONSOR = p.ID_SPONSOR
  AND c.ID_PLAN_PRODUCTO = p.ID_PLAN_PRODUCTO
LEFT JOIN sl_rp_liquidacion_totales_devoluciones t
  ON c.FECHA_ANIO_MES = t.FECHA_ANIO_MES
  AND c.ID_SPONSOR = t.ID_SPONSOR
  AND c.ID_PLAN_PRODUCTO = t.ID_PLAN_PRODUCTO
WHERE c.FECHA_ANIO_MES = {0}
ORDER BY c.FECHA_ANIO_MES";

    private const string SqlCount = @"
SELECT COUNT(*) AS [Value]
FROM sl_rp_liquidacion_cabecera_resumen c
LEFT JOIN
(
  SELECT FECHA_ANIO_MES, ID_SPONSOR, ID_PLAN_PRODUCTO,
    SUM(CASE WHEN TIPO_PAGO = 'PRIMER_PAGO' THEN CANTIDAD ELSE 0 END) AS PRIMEROS_PAGOS,
    SUM(CASE WHEN TIPO_PAGO = 'PAGO_RECURRENTE' THEN CANTIDAD ELSE 0 END) AS PAGOS_RECURRENTES,
    SUM(CASE WHEN TIPO_PAGO = 'NO_COBRADO' THEN CANTIDAD ELSE 0 END) AS NO_COBRADOS
  FROM sl_rp_liquidacion_pagos_mensuales
  GROUP BY FECHA_ANIO_MES, ID_SPONSOR, ID_PLAN_PRODUCTO
) p ON c.FECHA_ANIO_MES = p.FECHA_ANIO_MES AND c.ID_SPONSOR = p.ID_SPONSOR AND c.ID_PLAN_PRODUCTO = p.ID_PLAN_PRODUCTO
LEFT JOIN sl_rp_liquidacion_totales_devoluciones t
  ON c.FECHA_ANIO_MES = t.FECHA_ANIO_MES AND c.ID_SPONSOR = t.ID_SPONSOR AND c.ID_PLAN_PRODUCTO = t.ID_PLAN_PRODUCTO
WHERE c.FECHA_ANIO_MES = {0}";

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionResumenRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<ReporteLiquidacionResumenItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionResumenAsync(
        ReporteLiquidacionResumenConsultaRequest request,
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
            var resultados = await context.Set<LiquidacionResumenRow>()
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
            _loggerEventGrid.Error("Error al consultar liquidación resumen", ex);
            throw new ErrorOperacionException("Error al consultar liquidación resumen", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ReporteLiquidacionResumenItemDto>> ConsultarLiquidacionResumenParaExportarAsync(
        ReporteLiquidacionResumenExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var fechaAnioMes = request.FechaAnioMes ?? string.Empty;

            var resultados = await context.Set<LiquidacionResumenRow>()
                .FromSqlRaw(SqlBase, fechaAnioMes)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return resultados.Select(MapearAItemDto).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación resumen", ex);
            throw new ErrorOperacionException("Error al exportar liquidación resumen", ex);
        }
    }

    private static ReporteLiquidacionResumenItemDto MapearAItemDto(LiquidacionResumenRow r)
    {
        return new ReporteLiquidacionResumenItemDto
        {
            FechaAnioMes = r.FechaAnioMes,
            Sponsor = r.Sponsor,
            Producto = r.Producto,
            PlanesVendido = r.PlanesVendido.HasValue ? (decimal?)r.PlanesVendido.Value : null,
            CobrosRealizados = r.CobrosRealizados.HasValue ? (decimal?)r.CobrosRealizados.Value : null,
            PrimerosPagos = r.PrimerosPagos.HasValue ? (decimal?)r.PrimerosPagos.Value : null,
            PagosRecurrentes = r.PagosRecurrentes.HasValue ? (decimal?)r.PagosRecurrentes.Value : null,
            NoCobrados = r.NoCobrados.HasValue ? (decimal?)r.NoCobrados.Value : null,
            TotalSd = r.TotalSd,
            Devoluciones = r.Devoluciones,
            TotalVentas = r.TotalVentas,
            CmpValorNotas = r.CmpValorNotas,
            IdJson = r.IdJson,
            DescripcionJson = r.DescripcionJson
        };
    }
}
