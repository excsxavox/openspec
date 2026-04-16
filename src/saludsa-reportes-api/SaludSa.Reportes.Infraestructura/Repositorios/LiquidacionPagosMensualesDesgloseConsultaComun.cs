using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Filtros y utilidades compartidas entre los repositorios de desglose de pagos mensuales (primer y segundo pago).
/// </summary>
internal static class LiquidacionPagosMensualesDesgloseConsultaComun
{
    internal static IQueryable<TEntidad> AplicarFiltrosConsultaTotalesCabecera<TEntidad>(
        IQueryable<TEntidad> consulta,
        LiquidacionTotalesCabeceraConsultaRequest request)
        where TEntidad : LiquidacionDesgloseFacturacionComun
    {
        var (fechaDesde, fechaHastaExclusiva) = ObtenerRangoFechasCmpPagada(request);

        if (fechaDesde.HasValue)
            consulta = consulta.Where(t => t.CmpFechaPagada >= fechaDesde.Value && t.CmpFechaPagada < fechaHastaExclusiva);
        else
            consulta = consulta.Where(t => t.CmpFechaPagada != null && t.CmpFechaPagada < fechaHastaExclusiva);

        var idsProductos = ParsearIdsEnteros(request.Productos);
        if (idsProductos.Count > 0)
            consulta = consulta.Where(t => t.IdProducto != null && idsProductos.Contains(t.IdProducto.Value));

        var idsPlanes = ParsearIdsEnteros(request.Planes);
        if (idsPlanes.Count > 0)
            consulta = consulta.Where(t => t.IdPlanProducto != null && idsPlanes.Contains(t.IdPlanProducto.Value));

        var idsSponsors = ParsearIdsCortos(request.Sponsors);
        if (idsSponsors.Count > 0)
            consulta = consulta.Where(t => t.IdEmpresa != null && idsSponsors.Contains(t.IdEmpresa.Value));

        var idsGrupoProducto = ParsearIdsCortos(request.GrupoProducto);
        if (idsGrupoProducto.Count > 0)
            consulta = consulta.Where(t => t.IdGrupoProducto != null && idsGrupoProducto.Contains(t.IdGrupoProducto.Value));

        return consulta;
    }

    /// <summary>
    /// Construye la solicitud de consulta a partir de los parámetros de exportación.
    /// </summary>
    internal static LiquidacionTotalesCabeceraConsultaRequest CrearConsultaRequestDesdeExportar(
        LiquidacionTotalesCabeceraExportarRequest solicitudExportar)
        => new(
            solicitudExportar.FechaHasta,
            solicitudExportar.FechaDesde,
            solicitudExportar.Productos,
            solicitudExportar.Planes,
            solicitudExportar.Sponsors,
            solicitudExportar.GrupoProducto);

    /// <summary>
    /// Consulta agregada de liquidación pagos mensuales primer pago desglose (filtros + agrupación por mes/año/mes en letras).
    /// Equivale a GROUP BY MES, ANIO, MES_LETRAS y COUNT(ID_CLIENTE_PLAN_PRODUCTO) sobre la tabla filtrada.
    /// </summary>
    internal static IQueryable<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> ConstruirConsultaAgregadaPrimerPago(
        ReportesDbContext contexto,
        LiquidacionTotalesCabeceraConsultaRequest solicitud)
    {
        var consulta = contexto.LiquidacionPagosMensualesPrimerPagoDesglose.AsNoTracking().AsQueryable();
        consulta = AplicarFiltrosConsultaTotalesCabecera(consulta, solicitud);
        return ProyectarPrimerPago(AgregarAgrupacionPrimerPagoPorMesAnioMesLetras(consulta));
    }

    /// <summary>
    /// Consulta agregada de liquidación pagos mensuales segundo pago desglose (PRIMER_PAGO = 0, filtros + agrupación).
    /// </summary>
    internal static IQueryable<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> ConstruirConsultaAgregadaSegundoPago(
        ReportesDbContext contexto,
        LiquidacionTotalesCabeceraConsultaRequest solicitud)
    {
        var consulta = contexto.LiquidacionPagosMensualesSegundoPagoDesglose
            .AsNoTracking()
            .AsQueryable()
            .Where(t => t.PrimerPago == 0);
        consulta = AplicarFiltrosConsultaTotalesCabecera(consulta, solicitud);
        return ProyectarSegundoPago(AgregarAgrupacionDesglosePagosMensuales(consulta));
    }

    /// <summary>
    /// Orden estable para listados paginados y exportación (primer pago desglose: por año, mes y etiqueta de mes).
    /// </summary>
    internal static IOrderedQueryable<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> OrdenarResultadoDesglose(
        IQueryable<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> consulta)
        => consulta
            .OrderBy(x => x.Anio)
            .ThenBy(x => x.Mes)
            .ThenBy(x => x.MesLetras);

    /// <summary>
    /// Orden estable para listados paginados y exportación (segundo pago desglose).
    /// </summary>
    internal static IOrderedQueryable<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> OrdenarResultadoDesglose(
        IQueryable<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> consulta)
        => consulta
            .OrderBy(x => x.Anio)
            .ThenBy(x => x.Mes)
            .ThenBy(x => x.IdEmpresa)
            .ThenBy(x => x.IdPlanProducto);

    /// <summary>
    /// Agrupa el desglose de primer pago solo por MES, ANIO y MES_LETRAS (dimensiones de empresa/plan van solo en WHERE).
    /// </summary>
    private static IQueryable<LiquidacionPagosMensualesDesgloseFilaAgregada> AgregarAgrupacionPrimerPagoPorMesAnioMesLetras<TEntidad>(
        IQueryable<TEntidad> consultaFiltrada)
        where TEntidad : LiquidacionDesgloseFacturacionComun
    {
        return consultaFiltrada
            .GroupBy(t => new { t.Mes, t.Anio, t.MesLetras })
            .Select(g => new LiquidacionPagosMensualesDesgloseFilaAgregada
            {
                IdEmpresa = null,
                IdProducto = null,
                IdGrupoProducto = null,
                IdPlanProducto = null,
                IdPlanDetalle = null,
                Mes = g.Key.Mes,
                Anio = g.Key.Anio,
                MesLetras = g.Key.MesLetras,
                Cantidad = g.Count(x => x.IdClientePlanProducto != null)
            });
    }

    private static IQueryable<LiquidacionPagosMensualesDesgloseFilaAgregada> AgregarAgrupacionDesglosePagosMensuales<TEntidad>(
        IQueryable<TEntidad> consultaFiltrada)
        where TEntidad : LiquidacionDesgloseFacturacionComun
    {
        return consultaFiltrada
            .GroupBy(t => new { t.IdEmpresa, t.IdProducto, t.IdGrupoProducto, t.IdPlanProducto, t.IdPlanDetalle, t.Mes, t.Anio, t.MesLetras })
            .Select(g => new LiquidacionPagosMensualesDesgloseFilaAgregada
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

    private static IQueryable<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> ProyectarPrimerPago(
        IQueryable<LiquidacionPagosMensualesDesgloseFilaAgregada> filas)
        => filas.Select(r => new LiquidacionPagosMensualesPrimerPagoDesgloseItemDto
        {
            IdEmpresa = r.IdEmpresa,
            IdProducto = r.IdProducto,
            IdGrupoProducto = r.IdGrupoProducto,
            IdPlanProducto = r.IdPlanProducto,
            IdPlanDetalle = r.IdPlanDetalle,
            Mes = r.Mes,
            Anio = r.Anio,
            MesLetras = r.MesLetras,
            Cantidad = r.Cantidad
        });

    private static IQueryable<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> ProyectarSegundoPago(
        IQueryable<LiquidacionPagosMensualesDesgloseFilaAgregada> filas)
        => filas.Select(r => new LiquidacionPagosMensualesSegundoPagoDesgloseItemDto
        {
            IdEmpresa = r.IdEmpresa,
            IdProducto = r.IdProducto,
            IdGrupoProducto = r.IdGrupoProducto,
            IdPlanProducto = r.IdPlanProducto,
            IdPlanDetalle = r.IdPlanDetalle,
            Mes = r.Mes,
            Anio = r.Anio,
            MesLetras = r.MesLetras,
            Cantidad = r.Cantidad
        });

    private static (DateTime? FechaDesde, DateTime FechaHastaExclusiva) ObtenerRangoFechasCmpPagada(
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
        return (fechaDesde, fechaHastaExclusiva);
    }

    private static List<int> ParsearIdsEnteros(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();
    }

    private static List<short> ParsearIdsCortos(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }
}
