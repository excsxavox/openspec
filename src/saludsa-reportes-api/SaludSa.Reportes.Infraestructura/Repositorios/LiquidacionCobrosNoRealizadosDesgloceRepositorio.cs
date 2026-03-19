using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Liquidación Cobros No Realizados Desglose (sl_rp_liquidacion_cobros_no_realizados_desgloce).
/// Respeta el query: periodo = mes con fin = min(último día del mes, fecha actual); CMP_FECHA_A_PAGAR en periodo; CMP_FECHA_PAGADA nula o fuera del periodo; dos niveles de agregación; orden ANIO, ID.
/// </summary>
public class LiquidacionCobrosNoRealizadosDesgloceRepositorio : ILiquidacionCobrosNoRealizadosDesgloceRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionCobrosNoRealizadosDesgloceRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<LiquidacionCobrosNoRealizadosDesgloceItemDto> Datos, int TotalRegistros)> ConsultarCobrosNoRealizadosDesgloceAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var listaCompleta = await ObtenerResultadoAgregadoAsync(request, cancellationToken);
            var totalRegistros = listaCompleta.Count;
            var offset = (pagina - 1) * tamanoPagina;
            var datos = listaCompleta
                .Skip(offset)
                .Take(tamanoPagina)
                .ToList();
            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación cobros no realizados desglose", ex);
            throw new ErrorOperacionException("Error al consultar liquidación cobros no realizados desglose", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<LiquidacionCobrosNoRealizadosDesgloceItemDto>> ConsultarCobrosNoRealizadosDesgloceParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var consultaRequest = new LiquidacionTotalesCabeceraConsultaRequest(
                request.FechaHasta,
                request.FechaDesde,
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.GrupoProducto);
            return await ObtenerResultadoAgregadoAsync(consultaRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación cobros no realizados desglose", ex);
            throw new ErrorOperacionException("Error al exportar liquidación cobros no realizados desglose", ex);
        }
    }

    /// <summary>
    /// Obtiene el resultado con la lógica del query: periodo = mes (fin = min(último día mes, hoy)), filtros por no cobrado en periodo, dos niveles de agregación, orden ANIO, ID.
    /// </summary>
    private async Task<List<LiquidacionCobrosNoRealizadosDesgloceItemDto>> ObtenerResultadoAgregadoAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        CancellationToken cancellationToken)
    {
        var fechaHasta = Formato.StringToDateTime(request.FechaHasta)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        var fechaHastaDate = request.FechaHasta.Trim().Length == 10 ? fechaHasta.Date : fechaHasta;

        // Periodo: primer día del mes y fin = min(último día del mes, fecha actual) — respeta el query
        var periodStart = new DateTime(fechaHastaDate.Year, fechaHastaDate.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var lastDayOfMonth = periodStart.AddMonths(1).AddDays(-1);
        var today = DateTime.Today;
        var periodEnd = lastDayOfMonth > today ? today : lastDayOfMonth;

        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var query = context.LiquidacionCobrosNoRealizadosDesgloce
            .AsNoTracking()
            .AsQueryable();

        // CMP_FECHA_A_PAGAR entre inicio y fin del periodo
        query = query.Where(t =>
            t.CmpFechaAPagar >= periodStart
            && t.CmpFechaAPagar <= periodEnd);

        // CMP_FECHA_PAGADA IS NULL OR CMP_FECHA_PAGADA NOT BETWEEN periodStart AND periodEnd (no cobrado en periodo)
        query = query.Where(t =>
            t.CmpFechaPagada == null
            || t.CmpFechaPagada < periodStart
            || t.CmpFechaPagada > periodEnd);

        query = AplicarFiltrosListas(query, request);

        // Primer nivel: GROUP BY FECHA_VIGENCIA, MES_LETRAS; SELECT month, year, MES_LETRAS, COUNT(ID_CLIENTE_PLAN_PRODUCTO)
        var queryConVigencia = query.Where(t => t.FechaVigencia != null);
        var innerResult = await queryConVigencia
            .GroupBy(t => new { t.FechaVigencia, t.MesLetras })
            .Select(g => new
            {
                Id = g.Key.FechaVigencia!.Value.Month,
                Anio = g.Key.FechaVigencia!.Value.Year,
                Fecha = g.Key.MesLetras,
                Cantidad = g.Count(x => x.IdClientePlanProducto != null)
            })
            .ToListAsync(cancellationToken);

        // Segundo nivel: GROUP BY ANIO, ID, FECHA; SELECT ID, FECHA, COUNT(CANTIDAD) AS CANTIDAD; ORDER BY ANIO, ID
        var resultado = innerResult
            .GroupBy(x => new { x.Anio, x.Id, x.Fecha })
            .Select(g => new LiquidacionCobrosNoRealizadosDesgloceItemDto
            {
                Anio = g.Key.Anio,
                Id = g.Key.Id,
                Fecha = g.Key.Fecha,
                Cantidad = g.Count()
            })
            .OrderBy(x => x.Anio)
            .ThenBy(x => x.Id)
            .ToList();

        return resultado;
    }

    private static IQueryable<LiquidacionCobrosNoRealizadosDesgloce> AplicarFiltrosListas(
        IQueryable<LiquidacionCobrosNoRealizadosDesgloce> query,
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var idsProductos = ParsearIdsInt(request.Productos);
        if (idsProductos.Count > 0)
            query = query.Where(t => t.IdProducto != null && idsProductos.Contains(t.IdProducto.Value));

        var idsPlanes = ParsearIdsInt(request.Planes);
        if (idsPlanes.Count > 0)
            query = query.Where(t => t.IdPlanProducto != null && idsPlanes.Contains(t.IdPlanProducto.Value));

        var idsSponsors = ParsearIdsShort(request.Sponsors);
        if (idsSponsors.Count > 0)
            query = query.Where(t => t.IdEmpresa != null && idsSponsors.Contains(t.IdEmpresa.Value));

        var idsGrupoProducto = ParsearIdsShort(request.GrupoProducto);
        if (idsGrupoProducto.Count > 0)
            query = query.Where(t => t.IdGrupoProducto != null && idsGrupoProducto.Contains(t.IdGrupoProducto.Value));

        return query;
    }

    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();
    }

    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }
}
