using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de ventas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class VentaRepositorio : IVentaRepositorio
{
    private const int TamanoPaginaExportacionVentas = 2000;
    private const int GradoParalelismoMaximoExportacionVentas = 4;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto, logger y mapper.
    /// </summary>
    public VentaRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <summary>
    /// Consulta ventas con los filtros especificados y paginación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, productos, sponsors, zonificación, etc.)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros que coinciden con los filtros</returns>
    public async Task<(List<ReporteVentasItemDto> Datos, int TotalRegistros)> ConsultarVentasAsync(
        ReporteVentasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var filtros = new FiltrosVentasConfig
            {
                FechaDesdeStr = request.FechaDesde,
                FechaHastaStr = request.FechaHasta,
                Productos = request.Productos,
                Planes = request.Planes,
                Sponsors = request.Sponsors,
                GrupoProducto = request.GrupoProducto,
                Vendedores = request.Vendedores,
                FiltrosDinamicos = request.FiltrosDinamicos
            };
            var query = AplicarFiltrosVentas(context, filtros);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(dv => dv.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteVentasItemDto>>(resultados);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new InvalidOperationException("Error al consultar ventas. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Consulta todas las ventas que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, productos, sponsors, zonificación, etc.)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems para exportar</returns>
    public async Task<List<ReporteVentasItemDto>> ConsultarVentasParaExportarAsync(
        ReporteVentasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var filtros = new FiltrosVentasConfig
            {
                FechaDesdeStr = request.FechaDesde,
                FechaHastaStr = request.FechaHasta,
                Productos = request.Productos,
                Planes = request.Planes,
                Sponsors = request.Sponsors,
                GrupoProducto = request.GrupoProducto,
                Vendedores = request.Vendedores,
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            List<DetalleVenta> listaDetalle;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var query = AplicarFiltrosVentas(contextExport, filtros);
                var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
                if (totalRegistros == 0)
                    return new List<ReporteVentasItemDto>();

                var hayRegistrosSinId = await query.AnyAsync(d => d.IdClientePlanProducto == null, cancellationToken);

                var idsUnicos = (await query
                    .Where(d => d.IdClientePlanProducto != null)
                    .OrderByDescending(d => d.FechaVenta)
                    .Select(d => d.IdClientePlanProducto!.Value)
                    .ToListAsync(cancellationToken)).Distinct().ToList();

                var datosPorLotes = idsUnicos.Count > 0
                    ? await ExportarVentasPorLotesEnParaleloAsync(filtros, idsUnicos, cancellationToken)
                    : new List<DetalleVenta>();

                var sinId = hayRegistrosSinId
                    ? await ConsultarVentasSinIdClientePlanProductoParaExportarAsync(filtros, cancellationToken)
                    : new List<DetalleVenta>();

                listaDetalle = datosPorLotes.Concat(sinId)
                    .OrderByDescending(d => d.FechaVenta)
                    .ToList();
            }

            return _mapper.Map<List<ReporteVentasItemDto>>(listaDetalle);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new InvalidOperationException("Error al consultar ventas para exportar. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Configuración de filtros para el reporte de ventas
    /// </summary>
    private sealed class FiltrosVentasConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string FechaHastaStr { get; set; } = string.Empty;
        public List<string>? Productos { get; set; }
        public List<string>? Planes { get; set; }
        public List<string>? Sponsors { get; set; }
        public List<string>? GrupoProducto { get; set; }
        public List<string>? Vendedores { get; set; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de ventas.
    /// Esto evita la duplicación de código entre la consulta paginada y la de exportación.
    /// 
    /// REGLA: Si algún campo de filtro llega en null, ese filtro NO se aplica.
    /// </summary>
    private static IQueryable<DetalleVenta> AplicarFiltrosVentas(
        ReportesDbContext context,
        FiltrosVentasConfig filtros)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(filtros.FechaDesdeStr))
        {
            var fechaDesdeTemp = Formato.StringToDateTime(filtros.FechaDesdeStr) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            
            // Si la fecha no tiene hora (solo fecha), establecer a inicio del día (00:00:00)
            // Si tiene hora, mantenerla tal cual
            if (filtros.FechaDesdeStr.Trim().Length == 10) // Formato dd/MM/yyyy sin hora
            {
                fechaDesde = fechaDesdeTemp.Date; // Inicio del día (00:00:00)
            }
            else
            {
                fechaDesde = fechaDesdeTemp; // Mantener la hora que viene en el string
            }
        }

        var fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var query = context.DetalleVentas.AsNoTracking().AsQueryable();
        query = AplicarFiltroFechaVentas(query, fechaDesde, fechaHasta);
        query = AplicarFiltroProductosVentas(query, filtros.Productos);
        query = AplicarFiltroPlanesVentas(query, filtros.Planes);
        query = AplicarFiltroSponsorsVentas(query, filtros.Sponsors);
        query = AplicarFiltroGruposProductoVentas(query, filtros.GrupoProducto);
        query = AplicarFiltroVendedoresVentas(query, filtros.Vendedores);
        query = AplicarFiltrosDinamicosVentas(query, filtros.FiltrosDinamicos);

        return query;
    }

    /// <summary>
    /// Aplica filtro por rango de fechas (FechaVenta entre fechaDesde y fechaHasta).
    /// </summary>
    private static IQueryable<DetalleVenta> AplicarFiltroFechaVentas(
        IQueryable<DetalleVenta> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        
        // Si FechaDesde viene, aplicar filtro completo. Si no, solo filtrar por FechaHasta
        if (fechaDesde.HasValue)
        {
            return query.Where(dv => dv.FechaVenta >= fechaDesde.Value && dv.FechaVenta < fechaHastaExclusiva);
        }
        else
        {
            return query.Where(dv => dv.FechaVenta < fechaHastaExclusiva);
        }
    }

    /// <summary>
    /// Filtra por IDs de producto; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleVenta> AplicarFiltroProductosVentas(
        IQueryable<DetalleVenta> query,
        List<string>? productos)
    {
        var idsValidos = ParsearIdsInt(productos);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dv => dv.IdProducto != null && idsValidos.Contains(dv.IdProducto.Value));
    }

    /// <summary>
    /// Filtra por IDs de plan; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleVenta> AplicarFiltroPlanesVentas(
        IQueryable<DetalleVenta> query,
        List<string>? planes)
    {
        var idsValidos = ParsearIdsInt(planes);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dv => dv.IdPlan != null && idsValidos.Contains(dv.IdPlan.Value));
    }

    /// <summary>
    /// Filtra por IDs de sponsor; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleVenta> AplicarFiltroSponsorsVentas(
        IQueryable<DetalleVenta> query,
        List<string>? sponsors)
    {
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dv => dv.IdSponsor != null && idsValidos.Contains(dv.IdSponsor.Value));
    }

    /// <summary>
    /// Filtra por IDs de grupo de producto; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleVenta> AplicarFiltroGruposProductoVentas(
        IQueryable<DetalleVenta> query,
        List<string>? gruposProducto)
    {
        var idsValidos = ParsearIdsShort(gruposProducto);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dv => dv.IdGrupoProducto != null && idsValidos.Contains(dv.IdGrupoProducto.Value));
    }

    /// <summary>
    /// Parsea una lista de strings a enteros; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();
    }

    /// <summary>
    /// Parsea una lista de strings a short; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }

    /// <summary>
    /// Filtra por IDs de vendedor; si la lista es null, vacía o contiene solo valores no numéricos, no aplica filtro.
    /// Los valores se parsean como short (ID_VENDEDOR) para coincidir con otros reportes.
    /// Si vendedores está en "todos" (lista vacía o valores no numéricos), se ignora el filtro y se retornan todos los registros.
    /// </summary>
    private static IQueryable<DetalleVenta> AplicarFiltroVendedoresVentas(
        IQueryable<DetalleVenta> query,
        List<string>? vendedores)
    {
        // Si la lista es null o vacía, no aplicar filtro (equivalente a "todos")
        if (vendedores == null || vendedores.Count == 0)
            return query;

        // Parsear solo valores numéricos válidos como shorts
        var idsVendedores = ParsearIdsShort(vendedores);
        
        // Si después de parsear no hay IDs válidos (ej: solo venían strings como "todos"), no aplicar filtro
        if (idsVendedores.Count == 0)
            return query;

        // Aplicar filtro solo si hay IDs válidos
        return query.Where(dv => dv.IdVendedor != null && idsVendedores.Contains(dv.IdVendedor.Value));
    }

    /// <summary>
    /// Aplica filtros dinámicos de zonificación sobre ID_JSON (patrón LIKE por cada clave del diccionario).
    /// Soporta múltiples valores en arrays aplicando condiciones OR.
    /// </summary>
    private static IQueryable<DetalleVenta> AplicarFiltrosDinamicosVentas(
        IQueryable<DetalleVenta> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, dv => dv.IdJson, null);
    }

    /// <summary>
    /// Consulta filas de ventas sin <c>IdClientePlanProducto</c> para exportación, con el mismo orden por fecha de venta.
    /// </summary>
    private async Task<List<DetalleVenta>> ConsultarVentasSinIdClientePlanProductoParaExportarAsync(
        FiltrosVentasConfig filtros,
        CancellationToken cancellationToken)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = AplicarFiltrosVentas(context, filtros);
        return await query
            .Where(d => d.IdClientePlanProducto == null)
            .OrderByDescending(d => d.FechaVenta)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Materializa la exportación de ventas en páginas de <see cref="TamanoPaginaExportacionVentas"/>,
    /// con hasta <see cref="GradoParalelismoMaximoExportacionVentas"/> consultas concurrentes,
    /// cada una con su propio contexto EF (mismo criterio que exportación de Totales).
    /// </summary>
    private async Task<List<DetalleVenta>> ExportarVentasPorLotesEnParaleloAsync(
        FiltrosVentasConfig filtros,
        List<int> idsOrdenadosUnicos,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (idsOrdenadosUnicos.Count + TamanoPaginaExportacionVentas - 1) / TamanoPaginaExportacionVentas;
        var resultadosPorPagina = new List<DetalleVenta>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionVentas,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionVentas;
                var cantidad = Math.Min(TamanoPaginaExportacionVentas, idsOrdenadosUnicos.Count - inicio);
                var lote = idsOrdenadosUnicos.GetRange(inicio, cantidad);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryBase = AplicarFiltrosVentas(contextPagina, filtros);
                var queryPorIds = queryBase
                    .Where(d => d.IdClientePlanProducto != null && lote.Contains(d.IdClientePlanProducto.Value))
                    .OrderByDescending(d => d.FechaVenta);
                resultadosPorPagina[indicePagina] = await queryPorIds.ToListAsync(ct);
            });

        return resultadosPorPagina.SelectMany(static p => p).ToList();
    }

}
