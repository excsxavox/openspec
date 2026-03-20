using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Repositorio del reporte <c>sl_rp_liquidacion_totales_prima</c>: filtros por <c>CMP_FECHA_PAGADA</c> y listas,
/// <c>GroupBy</c> por dimensiones + prima + total tarifa, sumas de prima y monto pagado (estado 6).
/// </summary>
public class LiquidacionTotalesPrimaRepositorio : ILiquidacionTotalesPrimaRepositorio
{
    /// <summary>
    /// Estado de pago considerado “pagado” para acumular <see cref="LiquidacionTotalesPrimaItemDto.TotalPagado"/>.
    /// </summary>
    private const short ID_ESTADO_DE_PAGO_PAGADO = 6;

    private readonly IFabricDbContextFactory<ReportesDbContext> _fabricaContexto;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionTotalesPrimaRepositorio(
        IFabricDbContextFactory<ReportesDbContext> fabricaContexto,
        ILoggerPort loggerEventGrid)
    {
        _fabricaContexto = fabricaContexto ?? throw new ArgumentNullException(nameof(fabricaContexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<LiquidacionTotalesPrimaItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionTotalesPrimaAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var contexto = await _fabricaContexto.CreateDbContextAsync(cancellationToken);
            var consultaAgregada = AplicarFiltrosYAgregar(contexto, request);

            var totalRegistros = await consultaAgregada.CountAsync(cancellationToken);
            var desplazamiento = (pagina - 1) * tamanoPagina;

            var consultaPagina = OrdenarConsulta(consultaAgregada)
                .Skip(desplazamiento)
                .Take(tamanoPagina);
            var datos = await consultaPagina.ToListAsync(cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación totales prima", ex);
            throw new ErrorOperacionException("Error al consultar liquidación totales prima", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<LiquidacionTotalesPrimaItemDto>> ConsultarLiquidacionTotalesPrimaParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var contexto = await _fabricaContexto.CreateDbContextAsync(cancellationToken);
            var solicitudConsulta = new LiquidacionTotalesCabeceraConsultaRequest(
                request.FechaHasta,
                request.FechaDesde,
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.GrupoProducto);
            var consultaAgregada = AplicarFiltrosYAgregar(contexto, solicitudConsulta);

            var consultaExportar = OrdenarConsulta(consultaAgregada);
            return await consultaExportar.ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación totales prima", ex);
            throw new ErrorOperacionException("Error al exportar liquidación totales prima", ex);
        }
    }

    private static IOrderedQueryable<LiquidacionTotalesPrimaItemDto> OrdenarConsulta(
        IQueryable<LiquidacionTotalesPrimaItemDto> consultaAgregada)
    {
        return consultaAgregada
            .OrderBy(x => x.Sponsor)
            .ThenBy(x => x.Producto)
            .ThenBy(x => x.GrupoProducto)
            .ThenBy(x => x.Plan)
            .ThenBy(x => x.IdPlanProducto)
            .ThenBy(x => x.Prima);
    }

    /// <summary>
    /// Aplica filtros por fecha pagada y por listas opcionales de producto, plan, sponsor y grupo de producto.
    /// </summary>
    private static IQueryable<LiquidacionTotalesPrima> AplicarFiltrosConsultaLiquidacionTotalesPrima(
        IQueryable<LiquidacionTotalesPrima> consulta,
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var (fechaInicio, fechaFinExclusivo) = ObtenerRangoFechaPagada(request);

        consulta = consulta.Where(t =>
            t.CmpFechaPagada != null
            && t.CmpFechaPagada >= fechaInicio
            && t.CmpFechaPagada < fechaFinExclusivo);

        var idsProductos = ParsearIdsInt(request.Productos);
        if (idsProductos.Count > 0)
            consulta = consulta.Where(t => t.IdProducto != null && idsProductos.Contains(t.IdProducto.Value));

        var idsPlanes = ParsearIdsInt(request.Planes);
        if (idsPlanes.Count > 0)
            consulta = consulta.Where(t => t.IdPlanProducto != null && idsPlanes.Contains(t.IdPlanProducto.Value));

        var idsSponsors = ParsearIdsShort(request.Sponsors);
        if (idsSponsors.Count > 0)
            consulta = consulta.Where(t => t.IdEmpresa != null && idsSponsors.Contains(t.IdEmpresa.Value));

        var idsGrupoProducto = ParsearIdsShort(request.GrupoProducto);
        if (idsGrupoProducto.Count > 0)
            consulta = consulta.Where(t => t.IdGrupoProducto != null && idsGrupoProducto.Contains(t.IdGrupoProducto.Value));

        return consulta;
    }

    private static IQueryable<LiquidacionTotalesPrimaItemDto> AplicarFiltrosYAgregar(
        ReportesDbContext contexto,
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var consulta = AplicarFiltrosConsultaLiquidacionTotalesPrima(
            contexto.LiquidacionTotalesPrima.AsNoTracking().AsQueryable(),
            request);

        return consulta
            .GroupBy(t => new
            {
                t.CmpNombreEmpresa,
                t.CmpProducto,
                t.CmpNombreGrupoProducto,
                t.Plan,
                t.IdEmpresa,
                t.IdProducto,
                t.IdPlanProducto,
                t.IdGrupoProducto,
                t.Prima,
                t.TotalTarifa
            })
            .Select(g => new LiquidacionTotalesPrimaItemDto
            {
                Sponsor = g.Key.CmpNombreEmpresa,
                Producto = g.Key.CmpProducto,
                GrupoProducto = g.Key.CmpNombreGrupoProducto,
                Plan = g.Key.Plan,
                Prima = g.Key.Prima,
                TotalTarifa = g.Key.TotalTarifa,
                TotalPrima = g.Sum(x => x.Prima ?? 0),
                TotalPagado = g.Sum(x =>
                    x.IdEstadoDePago == ID_ESTADO_DE_PAGO_PAGADO ? (x.CmpMonto ?? 0) : 0),
                IdEmpresa = g.Key.IdEmpresa,
                IdProducto = g.Key.IdProducto,
                IdPlanProducto = g.Key.IdPlanProducto,
                IdGrupoProducto = g.Key.IdGrupoProducto
            });
    }

    /// <summary>
    /// Misma semántica que el reporte de tarifa/componentes: con <c>FechaDesde</c> y <c>FechaHasta</c> rango en fecha pagada;
    /// solo <c>FechaHasta</c> → mes calendario completo de esa fecha.
    /// </summary>
    private static (DateTime FechaInicio, DateTime FechaFinExclusivo) ObtenerRangoFechaPagada(
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var (fechaDesdeOpt, fechaHasta) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);
        if (fechaDesdeOpt.HasValue)
            return (fechaDesdeOpt.Value.Date, FechaHelper.ObtenerLimiteExclusivoFinDiaFechaHasta(fechaHasta));

        var inicioMes = new DateTime(fechaHasta.Year, fechaHasta.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return (inicioMes, inicioMes.AddMonths(1));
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
