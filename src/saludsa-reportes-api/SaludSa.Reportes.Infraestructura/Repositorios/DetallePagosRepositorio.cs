using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Detalle de Pagos usando Entity Framework Core con Microsoft Fabric (tabla sl_rp_detalle_pagos).
/// </summary>
public class DetallePagosRepositorio : IDetallePagosRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public DetallePagosRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<ReporteDetallePagosItemDto> Datos, int TotalRegistros)> ConsultarDetallePagosAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos);
            var query = ConstruirQuery(context, fechaDesde, fechaHastaExclusiva, request.Sponsors, filtros);

            var totalRegistros = await query.CountAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(x => x.FechaEfectivaPago)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = resultados.Select(MapearAItemDto).ToList();
            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar detalle de pagos", ex);
            throw new ErrorOperacionException("Error al consultar detalle de pagos", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ReporteDetallePagosItemDto>> ConsultarDetallePagosParaExportarAsync(
        ReporteDetallePagosExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos);
            var query = ConstruirQuery(context, fechaDesde, fechaHastaExclusiva, request.Sponsors, filtros);

            var resultados = await query
                .OrderByDescending(x => x.FechaEfectivaPago)
                .ToListAsync(cancellationToken);

            return resultados.Select(MapearAItemDto).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar detalle de pagos", ex);
            throw new ErrorOperacionException("Error al exportar detalle de pagos", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ReporteDetallePagosTotalesDto> ObtenerTotalesDetallePagosAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
            var filtros = BuildFiltrosDinamicos(request.Zona, request.Sucursal, request.Agencia, request.FiltrosDinamicos);
            var query = ConstruirQuery(context, fechaDesde, fechaHastaExclusiva, request.Sponsors, filtros);

            // Agregaciones en una sola consulta: totales del período
            var totalesPeriodo = await query
                .GroupBy(p => 1)
                .Select(g => new
                {
                    TotalRegistros = g.Count(),
                    TotalCobrosPeriodoValor = g.Sum(p => p.PrimaTotal ?? 0),
                    TotalCobrosTarjetasCantidad = g.Count(p => p.CobroTarjeta != null && p.CobroTarjeta > 0),
                    TotalCobrosTarjetasValor = g.Sum(p => p.CobroTarjeta ?? 0),
                    TotalImpuestosValor = g.Sum(p => p.ImpuestoRetenido ?? 0),
                    TotalImpuestosCantidad = g.Count(p => p.ImpuestoRetenido != null && p.ImpuestoRetenido > 0)
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (totalesPeriodo == null)
            {
                return new ReporteDetallePagosTotalesDto();
            }

            var cobrosCuentasCantidad = totalesPeriodo.TotalRegistros - totalesPeriodo.TotalCobrosTarjetasCantidad;
            var cobrosCuentasValor = totalesPeriodo.TotalCobrosPeriodoValor - totalesPeriodo.TotalCobrosTarjetasValor;
            if (cobrosCuentasValor < 0)
            {
                cobrosCuentasValor = 0;
            }

            return new ReporteDetallePagosTotalesDto
            {
                TotalRegistros = totalesPeriodo.TotalRegistros,
                TotalCobrosPeriodoCantidad = totalesPeriodo.TotalRegistros,
                TotalCobrosPeriodoValor = totalesPeriodo.TotalCobrosPeriodoValor,
                TotalCobrosCuentasCantidad = cobrosCuentasCantidad,
                TotalCobrosCuentasValor = cobrosCuentasValor,
                TotalCobrosTarjetasCantidad = totalesPeriodo.TotalCobrosTarjetasCantidad,
                TotalCobrosTarjetasValor = totalesPeriodo.TotalCobrosTarjetasValor,
                TotalImpuestosCantidad = totalesPeriodo.TotalImpuestosCantidad,
                TotalImpuestosValor = totalesPeriodo.TotalImpuestosValor,
                PrimaTotalTarjetasValor = totalesPeriodo.TotalCobrosTarjetasValor,
                TotalDevolucionesCantidad = 0,
                TotalDevolucionesValor = 0
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener totales de detalle de pagos", ex);
            throw new ErrorOperacionException("Error al obtener totales de detalle de pagos", ex);
        }
    }

    private static Dictionary<string, JsonElement>? BuildFiltrosDinamicos(
        List<string>? zona,
        List<string>? sucursal,
        List<string>? agencia,
        Dictionary<string, JsonElement>? filtrosExistentes)
    {
        var dict = filtrosExistentes != null
            ? new Dictionary<string, JsonElement>(filtrosExistentes)
            : new Dictionary<string, JsonElement>();

        if (zona != null && zona.Count > 0)
            dict["zona"] = JsonSerializer.SerializeToElement(zona);
        if (sucursal != null && sucursal.Count > 0)
            dict["sucursal"] = JsonSerializer.SerializeToElement(sucursal);
        if (agencia != null && agencia.Count > 0)
            dict["agencia"] = JsonSerializer.SerializeToElement(agencia);

        return dict.Count > 0 ? dict : null;
    }

    private static IQueryable<DetallePago> ConstruirQuery(
        ReportesDbContext context,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        List<string>? sponsors,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        var query = context.DetallePagos.AsNoTracking().AsQueryable();

        query = query.Where(p => p.FechaEfectivaPago != null && p.FechaEfectivaPago.Value < fechaHastaExclusiva);

        if (fechaDesde.HasValue)
        {
            query = query.Where(p =>
                p.FechaEfectivaPago != null && p.FechaEfectivaPago.Value >= fechaDesde.Value);
        }

        query = AplicarFiltroSponsors(query, sponsors);
        query = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, p => p.IdJson!, null);

        return query;
    }

    private static IQueryable<DetallePago> AplicarFiltroSponsors(
        IQueryable<DetallePago> query,
        List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return query;

        var ids = sponsors
            .Where(s => !string.IsNullOrWhiteSpace(s) && short.TryParse(s.Trim(), out _))
            .Select(s => short.Parse(s!.Trim()))
            .Distinct()
            .ToList();

        if (ids.Count == 0)
            return query;

        return query.Where(p => p.IdSponsor != null && ids.Contains(p.IdSponsor.Value));
    }

    private static ReporteDetallePagosItemDto MapearAItemDto(DetallePago p)
    {
        return new ReporteDetallePagosItemDto
        {
            IdPagoCuota = p.IdPagoCuota,
            IdClientePlanProducto = p.IdClientePlanProducto,
            IdPlanProducto = p.IdPlanProducto,
            IdProducto = p.IdProducto,
            IdSponsor = p.IdSponsor,
            Sponsor = p.Sponsor,
            NumeroPoliza = p.NumeroPoliza,
            NumeroCertificado = p.NumeroCertificado,
            TipoIdentificacion = p.TipoIdentificacion,
            Producto = p.Producto,
            Plan = p.Plan,
            TipoCuenta = p.TipoCuenta,
            PrimaTotal = p.PrimaTotal,
            CobroTarjeta = p.CobroTarjeta,
            PrimaNeta = p.PrimaNeta,
            IdJson = p.IdJson,
            AnioPago = p.AnioPago,
            MesPago = p.MesPago,
            FechaAnioMes = p.FechaAnioMes,
            FechaCarga = p.FechaCarga != null ? Formato.DateTimeToString(p.FechaCarga) : null,
            Sponsor2 = p.Sponsor2,
            IdSucursal = p.IdSucursal,
            NumeroIdentificacion = p.NumeroIdentificacion,
            NombresTitular = p.NombresTitular,
            FechaEfectivaPago = p.FechaEfectivaPago != null ? Formato.DateToString(p.FechaEfectivaPago) : null,
            FechaCobertura = p.FechaCobertura != null ? Formato.DateToString(p.FechaCobertura) : null,
            FechaRealPrimerPago = p.FechaRealPrimerPago != null ? Formato.DateToString(p.FechaRealPrimerPago) : null,
            FechaProceso = p.FechaProceso != null ? Formato.DateToString(p.FechaProceso) : null,
            IdGrupoProducto = p.IdGrupoProducto,
            GrupoProducto = p.GrupoProducto,
            ImpuestoRetenido = p.ImpuestoRetenido,
            IdEstadoDePago = p.IdEstadoDePago,
            FechaAPagar = p.FechaAPagar != null ? Formato.DateToString(p.FechaAPagar) : null,
            Periodo = p.Periodo
        };
    }
}
