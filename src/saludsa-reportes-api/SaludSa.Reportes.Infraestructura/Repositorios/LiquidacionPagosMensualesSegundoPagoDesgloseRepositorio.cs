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
/// Implementación del repositorio de Liquidación Pagos Mensuales Segundo Pago Desglose (sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose).
/// Aplica filtros por fechas (CMP_FECHA_PAGADA), PRIMER_PAGO = 0, Productos, Planes, Sponsors, GrupoProducto y agrupa por empresa, producto, grupo, plan, plan detalle, mes, año, mes letras.
/// </summary>
public class LiquidacionPagosMensualesSegundoPagoDesgloseRepositorio : ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionPagosMensualesSegundoPagoDesgloseRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> Datos, int TotalRegistros)> ConsultarPagosMensualesSegundoPagoDesgloseAsync(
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
                .OrderBy(x => x.Anio)
                .ThenBy(x => x.Mes)
                .ThenBy(x => x.IdEmpresa)
                .ThenBy(x => x.IdPlanProducto)
                .Skip(offset)
                .Take(tamanoPagina);
            var datos = await queryPagina.ToListAsync(cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación pagos mensuales segundo pago desglose", ex);
            throw new ErrorOperacionException("Error al consultar liquidación pagos mensuales segundo pago desglose", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto>> ConsultarPagosMensualesSegundoPagoDesgloseParaExportarAsync(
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
                .OrderBy(x => x.Anio)
                .ThenBy(x => x.Mes)
                .ThenBy(x => x.IdEmpresa)
                .ThenBy(x => x.IdPlanProducto);
            return await queryExportar.ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación pagos mensuales segundo pago desglose", ex);
            throw new ErrorOperacionException("Error al exportar liquidación pagos mensuales segundo pago desglose", ex);
        }
    }

    private static IQueryable<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> AplicarFiltrosYAgregar(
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

        var query = context.LiquidacionPagosMensualesSegundoPagoDesglose
            .AsNoTracking()
            .AsQueryable()
            .Where(t => t.PrimerPago == 0);

        if (fechaDesde.HasValue)
            query = query.Where(t => t.CmpFechaPagada >= fechaDesde.Value && t.CmpFechaPagada < fechaHastaExclusiva);
        else
            query = query.Where(t => t.CmpFechaPagada != null && t.CmpFechaPagada < fechaHastaExclusiva);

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
            .GroupBy(t => new { t.IdEmpresa, t.IdProducto, t.IdGrupoProducto, t.IdPlanProducto, t.IdPlanDetalle, t.Mes, t.Anio, t.MesLetras })
            .Select(g => new LiquidacionPagosMensualesSegundoPagoDesgloseItemDto
            {
                IdEmpresa = g.Key.IdEmpresa,
                IdProducto = g.Key.IdProducto,
                IdGrupoProducto = g.Key.IdGrupoProducto,
                IdPlanProducto = g.Key.IdPlanProducto,
                IdPlanDetalle = g.Key.IdPlanDetalle,
                Mes = g.Key.Mes,
                Anio = g.Key.Anio,
                MesLetras = g.Key.MesLetras,
                Cantidad = g.Count(x => x.IdClientePlanProducto != null)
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
