using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Consulta Detalle de Pagos Grupales (sl_rp_detalle_pagos_por_producto).
/// </summary>
public partial class DetallePagosRepositorio
{
    /// <inheritdoc />
    public async Task<(List<ReporteDetallePagosGrupalesItemDto> Datos, int TotalRegistros)> ConsultarDetallePagosGrupalesAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime fechaDesde,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var criterios = ConstruirCriteriosDesdeRequestGrupales(request);
            var baseQuery = ConstruirQueryDetallePagosGrupales(context, fechaDesde, criterios);

            var gruposRaw = await baseQuery
                .GroupBy(x => new { x.Producto, x.PlanProducto })
                .Select(g => new
                {
                    g.Key.Producto,
                    g.Key.PlanProducto,
                    Cnt = g.Count(x => x.Identificacion != null),
                    MaxTar = g.Max(x => x.TotalTarifa)
                })
                .ToListAsync(cancellationToken);

            var gruposOrdenados = gruposRaw
                .OrderBy(x => x.Producto)
                .Select(x => new ReporteDetallePagosGrupalesItemDto
                {
                    Producto = x.Producto,
                    PlanProducto = x.PlanProducto,
                    TotalTitulares = x.Cnt,
                    PrimaTotal = x.MaxTar,
                    Total = x.MaxTar.HasValue ? x.Cnt * x.MaxTar.Value : null,
                    Orden = 1
                })
                .ToList();

            var countAll = await baseQuery.CountAsync(cancellationToken);
            var maxTarifaGlobal = await baseQuery.MaxAsync(x => x.TotalTarifa, cancellationToken);

            var filaTotal = new ReporteDetallePagosGrupalesItemDto
            {
                Producto = DetallePagosGrupalesConstantes.ProductoTotal,
                PlanProducto = DetallePagosGrupalesConstantes.PlanProductoTotalVacio,
                TotalTitulares = countAll,
                PrimaTotal = null,
                Total = maxTarifaGlobal.HasValue ? countAll * maxTarifaGlobal.Value : null,
                Orden = 2
            };

            var listaCompleta = new List<ReporteDetallePagosGrupalesItemDto>(gruposOrdenados.Count + 1);
            listaCompleta.AddRange(gruposOrdenados);
            listaCompleta.Add(filaTotal);

            var totalRegistros = listaCompleta.Count - 1;

            if (!pagina.HasValue || !tamanoPagina.HasValue)
                return (listaCompleta, totalRegistros);

            var skip = (pagina.Value - 1) * tamanoPagina.Value;
            var paginaDatos = listaCompleta.Skip(skip).Take(tamanoPagina.Value).ToList();
            return (paginaDatos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar detalle de pagos grupales", ex);
            throw new ErrorOperacionException("Error al consultar detalle de pagos grupales", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ReporteDetallePagosGrupalesDetalleFilaDto>> ConsultarDetallePagosGrupalesFilasDetalleAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime fechaDesde,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var criterios = ConstruirCriteriosDesdeRequestGrupales(request);
            List<ReporteDetallePagosGrupalesDetalleFilaDto> filas;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var baseQuery = ConstruirQueryDetallePagosGrupales(contextExport, fechaDesde, criterios);
                var totalRegistros = await baseQuery.CountOptimizadoAsync(cancellationToken);
                if (totalRegistros == 0)
                    return new List<ReporteDetallePagosGrupalesDetalleFilaDto>();

                filas = await ExportarGrupalesFilasDetallePorLotesParaleloAsync(
                    fechaDesde,
                    criterios,
                    totalRegistros,
                    cancellationToken);
            }

            return filas;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar filas de detalle de pagos grupales", ex);
            throw new ErrorOperacionException("Error al consultar filas de detalle de pagos grupales", ex);
        }
    }

    /// <summary>
    /// Materializa el detalle grupal en ventanas <c>OFFSET</c>/<c>FETCH</c> paralelas con un contexto por lote.
    /// <see cref="DetallePagosPorProducto"/> no expone identificador surrogate; el orden coincide con la consulta monolítica (<c>Identificacion</c>).
    /// </summary>
    /// <param name="fechaDesde">Fecha tope del criterio de vigencia/cancelación (misma que la consulta base).</param>
    /// <param name="criterios">Filtros equivalentes a la consulta ya contada.</param>
    /// <param name="totalRegistros">Total de filas con los mismos filtros.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    private async Task<List<ReporteDetallePagosGrupalesDetalleFilaDto>> ExportarGrupalesFilasDetallePorLotesParaleloAsync(
        DateTime fechaDesde,
        CriteriosQueryLiquidacionDetallePagos criterios,
        int totalRegistros,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (totalRegistros + TamanoPaginaExportacionDetallePagos - 1) / TamanoPaginaExportacionDetallePagos;
        var resultadosPorPagina = new List<ReporteDetallePagosGrupalesDetalleFilaDto>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionDetallePagos,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionDetallePagos;
                var cantidad = Math.Min(TamanoPaginaExportacionDetallePagos, totalRegistros - inicio);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryPorVentana = ConstruirQueryDetallePagosGrupales(contextPagina, fechaDesde, criterios)
                    .OrderBy(x => x.Identificacion)
                    .Skip(inicio)
                    .Take(cantidad)
                    .Select(x => new ReporteDetallePagosGrupalesDetalleFilaDto
                    {
                        Producto = x.Producto,
                        PlanProducto = x.PlanProducto,
                        Identificacion = x.Identificacion,
                        NombreCompleto = x.NombreCompleto,
                        TotalTarifa = x.TotalTarifa
                    });

                resultadosPorPagina[indicePagina] = await queryPorVentana.ToListAsync(ct);
            });

        return resultadosPorPagina.SelectMany(static pagina => pagina).ToList();
    }

    /// <summary>
    /// Construye criterios de consulta grupales a partir del request (misma lógica que el resumen agregado).
    /// </summary>
    private static CriteriosQueryLiquidacionDetallePagos ConstruirCriteriosDesdeRequestGrupales(ReporteDetallePagosConsultaRequest request)
    {
        var seleccionadoTodos = request.SeleccionadoTodos ?? new List<string>();
        var productosEfectivos = request.Productos ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos);
        var planesEfectivos = request.Planes ?? ExtraerListaDesdeFiltro(request.FiltrosDinamicos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes);
        return new CriteriosQueryLiquidacionDetallePagos
        {
            Sponsors = request.Sponsors,
            GruposProducto = request.GruposProducto,
            Productos = productosEfectivos,
            Planes = planesEfectivos,
            FiltrosZonificacion = null,
            FiltrosCompletosRequest = request.FiltrosDinamicos,
            SeleccionadoTodos = seleccionadoTodos
        };
    }

    /// <summary>
    /// Filtros sobre sl_rp_detalle_pagos_por_producto: fechas de venta/cancelación, ID_EMPRESA, producto/plan.
    /// La tabla no tiene ID_JSON ni columnas de grupo de producto; no se aplica zonificación ni filtro por grupo.
    /// </summary>
    private static IQueryable<DetallePagosPorProducto> ConstruirQueryDetallePagosGrupales(
        ReportesDbContext context,
        DateTime fechaDesde,
        CriteriosQueryLiquidacionDetallePagos c)
    {
        var query = context.DetallePagosPorProducto.AsNoTracking().AsQueryable();
        var fechaDesdeDia = fechaDesde.Date;
        var fechaSentinela = DetallePagosGrupalesConstantes.FechaCancelacionSinCancelacion.Date;

        query = query.Where(x =>
            x.FechaVenta.HasValue && x.FechaVenta.Value.Date < fechaDesdeDia);
        query = query.Where(x =>
            x.FechaCancelacion.HasValue &&
            (x.FechaCancelacion.Value.Date >= fechaDesdeDia || x.FechaCancelacion.Value.Date == fechaSentinela));

        if (!EstaEnSeleccionadoTodos(c.SeleccionadoTodos, "sponsor", "sponsors"))
        {
            var ids = ObtenerSponsorIdsParaQuery(c.Sponsors);
            if (ids.Count > 0)
                query = query.Where(p => p.IdEmpresa != null && ids.Contains(p.IdEmpresa.Value));
        }

        query = AplicarFiltrosProductoPlanGrupal(query, c.Productos, c.Planes, c.FiltrosCompletosRequest, c.SeleccionadoTodos);

        return query;
    }

    private static IQueryable<DetallePagosPorProducto> AplicarFiltrosProductoPlanGrupal(
        IQueryable<DetallePagosPorProducto> query,
        List<string>? productos,
        List<string>? planes,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        List<string>? seleccionadoTodos)
    {
        query = AplicarFiltroProductoGrupal(query, productos, filtrosDinamicos, seleccionadoTodos);
        query = AplicarFiltroPlanGrupal(query, planes, filtrosDinamicos, seleccionadoTodos);
        return query;
    }

    private static IQueryable<DetallePagosPorProducto> AplicarFiltroProductoGrupal(
        IQueryable<DetallePagosPorProducto> query,
        List<string>? productos,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        List<string>? seleccionadoTodos)
    {
        if (EstaEnSeleccionadoTodos(seleccionadoTodos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos))
            return query;
        var lista = productos ?? ExtraerListaDesdeFiltro(filtrosDinamicos, DetallePagosFiltroClavesConstantes.Producto, DetallePagosFiltroClavesConstantes.Productos);
        if (lista == null || lista.Count == 0)
            return query;
        var valoresLimpios = lista.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToList();
        if (valoresLimpios.Count == 0)
            return query;
        var (ids, nombres) = ParsearValoresAIdsYNombres(valoresLimpios);
        return AplicarFiltroIdsYNombresProductoGrupal(query, ids, nombres);
    }

    private static IQueryable<DetallePagosPorProducto> AplicarFiltroIdsYNombresProductoGrupal(
        IQueryable<DetallePagosPorProducto> query,
        List<int> ids,
        List<string> nombres)
    {
        if (ids.Count > 0 && nombres.Count > 0)
            return query.Where(p => (p.IdProducto != null && ids.Contains(p.IdProducto.Value)) || (p.Producto != null && nombres.ToHashSet(StringComparer.OrdinalIgnoreCase).Contains(p.Producto.Trim())));
        if (ids.Count > 0)
            return query.Where(p => p.IdProducto != null && ids.Contains(p.IdProducto.Value));
        if (nombres.Count > 0)
        {
            var set = nombres.ToHashSet(StringComparer.OrdinalIgnoreCase);
            return query.Where(p => p.Producto != null && set.Contains(p.Producto.Trim()));
        }
        return query;
    }

    private static IQueryable<DetallePagosPorProducto> AplicarFiltroPlanGrupal(
        IQueryable<DetallePagosPorProducto> query,
        List<string>? planes,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        List<string>? seleccionadoTodos)
    {
        if (EstaEnSeleccionadoTodos(seleccionadoTodos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes))
            return query;
        var lista = planes ?? ExtraerListaDesdeFiltro(filtrosDinamicos, DetallePagosFiltroClavesConstantes.Plan, DetallePagosFiltroClavesConstantes.Planes);
        if (lista == null || lista.Count == 0)
            return query;
        var valoresLimpios = lista.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()).ToList();
        if (valoresLimpios.Count == 0)
            return query;
        var (ids, nombres) = ParsearValoresAIdsYNombres(valoresLimpios);
        return AplicarFiltroIdsYNombresPlanGrupal(query, ids, nombres);
    }

    private static IQueryable<DetallePagosPorProducto> AplicarFiltroIdsYNombresPlanGrupal(
        IQueryable<DetallePagosPorProducto> query,
        List<int> ids,
        List<string> nombres)
    {
        if (ids.Count > 0 && nombres.Count > 0)
            return query.Where(p => (p.IdPlan != null && ids.Contains(p.IdPlan.Value)) || (p.PlanProducto != null && nombres.ToHashSet(StringComparer.OrdinalIgnoreCase).Contains(p.PlanProducto.Trim())));
        if (ids.Count > 0)
            return query.Where(p => p.IdPlan != null && ids.Contains(p.IdPlan.Value));
        if (nombres.Count > 0)
        {
            var set = nombres.ToHashSet(StringComparer.OrdinalIgnoreCase);
            return query.Where(p => p.PlanProducto != null && set.Contains(p.PlanProducto.Trim()));
        }
        return query;
    }
}
