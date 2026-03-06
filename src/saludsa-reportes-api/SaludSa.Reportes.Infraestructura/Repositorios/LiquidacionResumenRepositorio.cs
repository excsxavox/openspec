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
/// Implementación del repositorio de Liquidación Resumen usando Entity Framework (LINQ).
/// Consulta sl_rp_liquidacion_cabecera_resumen con LEFT JOIN a pagos mensuales agrupados y totales devoluciones.
/// </summary>
public class LiquidacionResumenRepositorio : ILiquidacionResumenRepositorio
{
    private const string TipoPagoPrimerPago = "PRIMER_PAGO";
    private const string TipoPagoRecurrente = "PAGO_RECURRENTE";
    private const string TipoPagoNoCobrado = "NO_COBRADO";

    /// <summary>
    /// Resultado agrupado de pagos mensuales para el join (reduce complejidad cognitiva del método principal).
    /// </summary>
    private sealed class PagosAgrupadosResult
    {
        public string? FechaAnioMes { get; init; }
        public short? IdSponsor { get; init; }
        public int? IdPlanProducto { get; init; }
        public long PrimerosPagos { get; init; }
        public long PagosRecurrentes { get; init; }
        public long NoCobrados { get; init; }
    }

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    /// <param name="dbContextFactory">Factoría del contexto de base de datos</param>
    /// <param name="loggerEventGrid">Logger para eventos y excepciones</param>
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

            var query = ConstruirQueryResumen(context, fechaAnioMes);
            var totalRegistros = await query.CountAsync(cancellationToken);

            var datos = await query
                .OrderBy(x => x.FechaAnioMes)
                .Skip(offset)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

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

            var resultados = await ConstruirQueryResumen(context, fechaAnioMes)
                .OrderBy(x => x.FechaAnioMes)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación resumen", ex);
            throw new ErrorOperacionException("Error al exportar liquidación resumen", ex);
        }
    }

    private static IQueryable<ReporteLiquidacionResumenItemDto> ConstruirQueryResumen(ReportesDbContext context, string fechaAnioMes)
    {
        var pagosAgrupados = ObtenerPagosAgrupadosPorClave(context, fechaAnioMes);
        var cabeceraFiltrada = context.LiquidacionCabeceraResumen
            .AsNoTracking()
            .Where(c => c.FechaAnioMes == fechaAnioMes);
        var totalesFiltrados = context.LiquidacionTotalesDevoluciones
            .AsNoTracking()
            .Where(t => t.FechaAnioMes == fechaAnioMes);

        var query = from c in cabeceraFiltrada
            join p in pagosAgrupados
                on new { c.FechaAnioMes, c.IdSponsor, c.IdPlanProducto }
                equals new { p.FechaAnioMes, p.IdSponsor, p.IdPlanProducto }
                into pJoin
            from p in pJoin.DefaultIfEmpty()
            join t in totalesFiltrados
                on new { c.FechaAnioMes, c.IdSponsor, c.IdPlanProducto }
                equals new { t.FechaAnioMes, t.IdSponsor, t.IdPlanProducto }
                into tJoin
            from t in tJoin.DefaultIfEmpty()
            select new ReporteLiquidacionResumenItemDto
            {
                FechaAnioMes = c.FechaAnioMes,
                Sponsor = c.Sponsor,
                Producto = c.Producto,
                PlanesVendido = (decimal?)c.PlanesVendido,
                CobrosRealizados = (decimal?)c.CobrosRealizados,
                PrimerosPagos = p != null ? (decimal?)p.PrimerosPagos : null,
                PagosRecurrentes = p != null ? (decimal?)p.PagosRecurrentes : null,
                NoCobrados = p != null ? (decimal?)p.NoCobrados : null,
                TotalSd = t != null ? t.TotalSd : null,
                Devoluciones = t != null ? t.Devoluciones : null,
                TotalVentas = t != null ? t.TotalVentas : null,
                CmpValorNotas = t != null ? t.CmpValorNotas : null,
                IdJson = c.IdJson,
                DescripcionJson = c.DescripcionJson
            };

        return query;
    }

    private static IQueryable<PagosAgrupadosResult> ObtenerPagosAgrupadosPorClave(ReportesDbContext context, string fechaAnioMes)
    {
        return context.LiquidacionPagosMensuales
            .AsNoTracking()
            .Where(p => p.FechaAnioMes == fechaAnioMes)
            .GroupBy(p => new { p.FechaAnioMes, p.IdSponsor, p.IdPlanProducto })
            .Select(g => new PagosAgrupadosResult
            {
                FechaAnioMes = g.Key.FechaAnioMes,
                IdSponsor = g.Key.IdSponsor,
                IdPlanProducto = g.Key.IdPlanProducto,
                PrimerosPagos = g.Sum(x => x.TipoPago == TipoPagoPrimerPago ? (x.Cantidad ?? 0) : 0),
                PagosRecurrentes = g.Sum(x => x.TipoPago == TipoPagoRecurrente ? (x.Cantidad ?? 0) : 0),
                NoCobrados = g.Sum(x => x.TipoPago == TipoPagoNoCobrado ? (x.Cantidad ?? 0) : 0)
            });
    }
}
