using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Liquidación Totales Cabecera (sl_rp_liquidacion_totales_cabecera).
/// Aplica filtros por fechas, Productos, Planes, Sponsors, GrupoProducto y agrupa por sponsor, producto, grupo producto, plan.
/// </summary>
public class LiquidacionTotalesCabeceraRepositorio : ILiquidacionTotalesCabeceraRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionTotalesCabeceraRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<LiquidacionTotalesCabeceraItemDto> Datos, int TotalRegistros)> ConsultarLiquidacionTotalesCabeceraAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var queryAgregado = AplicarFiltrosYAgregar(context, request);

            var totalRegistros = await queryAgregado.CountAsync(cancellationToken);
            var offset = (pagina - 1) * tamanoPagina;

            var queryPagina = queryAgregado
                .OrderBy(x => x.Sponsor)
                .ThenBy(x => x.Producto)
                .ThenBy(x => x.GrupoProducto)
                .ThenBy(x => x.Plan)
                .Skip(offset)
                .Take(tamanoPagina);
            var datos = await queryPagina.ToListAsync(cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación totales cabecera", ex);
            throw new ErrorOperacionException("Error al consultar liquidación totales cabecera", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<LiquidacionTotalesCabeceraItemDto>> ConsultarLiquidacionTotalesCabeceraParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var consultaRequest = new LiquidacionTotalesCabeceraConsultaRequest(
                request.FechaHasta,
                request.FechaDesde,
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.GrupoProducto);
            var queryAgregado = AplicarFiltrosYAgregar(context, consultaRequest);

            var queryExportar = queryAgregado
                .OrderBy(x => x.Sponsor)
                .ThenBy(x => x.Producto)
                .ThenBy(x => x.GrupoProducto)
                .ThenBy(x => x.Plan);
            return await queryExportar.ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación totales cabecera", ex);
            throw new ErrorOperacionException("Error al exportar liquidación totales cabecera", ex);
        }
    }

    /// <summary>
    /// Aplica filtros sobre la tabla y agrupa por CmpNombreEmpresa, CmpProducto, CmpNombreGrupoProducto, Plan proyectando al DTO.
    /// </summary>
    private static IQueryable<LiquidacionTotalesCabeceraItemDto> AplicarFiltrosYAgregar(
        ReportesDbContext context,
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            fechaDesde = Formato.StringToDateTime(request.FechaDesde)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            if (request.FechaDesde.Trim().Length == 10)
                fechaDesde = fechaDesde.Value.Date;
        }

        var fechaHasta = Formato.StringToDateTime(request.FechaHasta)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        var fechaHastaExclusiva = FechaHelper.ObtenerLimiteExclusivoFinDiaFechaHasta(fechaHasta);

        var query = context.LiquidacionTotalesCabecera.AsNoTracking().AsQueryable();

        if (fechaDesde.HasValue)
            query = query.Where(t => t.MesPago >= fechaDesde.Value && t.MesPago < fechaHastaExclusiva);
        else
            query = query.Where(t => t.MesPago != null && t.MesPago < fechaHastaExclusiva);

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

        return query
            .GroupBy(t => new { t.CmpNombreEmpresa, t.CmpProducto, t.CmpNombreGrupoProducto, t.Plan })
            .Select(g => new LiquidacionTotalesCabeceraItemDto
            {
                Sponsor = g.Key.CmpNombreEmpresa,
                Producto = g.Key.CmpProducto,
                GrupoProducto = g.Key.CmpNombreGrupoProducto,
                Plan = g.Key.Plan,
                TotalPagos = g.Sum(x => x.Pagos ?? 0),
                TotalDevoluciones = g.Sum(x => x.Devoluciones ?? 0),
                TotalNumeroPagos = g.Sum(x => x.NumeroPagos ?? 0),
                TotalNumeroDevoluciones = g.Sum(x => x.NumeroDevoluciones ?? 0),
                VentaTotal = g.Sum(x => (x.Pagos ?? 0) - (x.Devoluciones ?? 0))
            });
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
