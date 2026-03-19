using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Construye consultas LINQ para el reporte de cancelaciones
/// (sl_rp_cancelaciones_automaticas, sl_rp_cancelaciones_retenidas).
/// </summary>
internal static class CancelacionesQueryBuilder
{
    /// <summary>
    /// Construye IQueryable de CancelacionVistaRow con los filtros aplicados.
    /// Según TipoCancelacion (1/2) o TipoReporte (Retenido/Cancelado/Consolidado) se consulta
    /// solo sl_rp_cancelaciones_automaticas, solo sl_rp_cancelaciones_retenidas, o la unión de ambas.
    /// </summary>
    public static IQueryable<CancelacionVistaRow> ConstruirQuery(
        ReportesDbContext context,
        CancelacionesFiltrosConsulta filtros)
    {
        IQueryable<CancelacionVistaRow> query;

        if (filtros.TipoCancelacion == 1)
        {
            query = AplicarFiltros(MapearAutomaticasAVistaRow(context.CancelacionesAutomaticas), filtros, esUnion: false);
        }
        else if (filtros.TipoCancelacion == 2)
        {
            query = AplicarFiltros(MapearRetenidasAVistaRow(context.CancelacionesRetenidas), filtros, esUnion: false);
        }
        else
        {
            // Sin TipoCancelacion: la tabla(s) dependen de TipoReporte (front)
            query = ResolverFuentePorTipoReporte(context, filtros);
        }

        return query.OrderByDescending(x => x.FechaRegistro);
    }

    /// <summary>
    /// Retenido → solo retenidas; Cancelado → solo automáticas; Consolidado o null → unión de ambas.
    /// </summary>
    private static IQueryable<CancelacionVistaRow> ResolverFuentePorTipoReporte(
        ReportesDbContext context,
        CancelacionesFiltrosConsulta filtros)
    {
        var tipoReporte = filtros.TipoReporte;

        if (tipoReporte == TipoReporteCancelaciones.Retenido)
        {
            return AplicarFiltros(MapearRetenidasAVistaRow(context.CancelacionesRetenidas), filtros, esUnion: true);
        }

        if (tipoReporte == TipoReporteCancelaciones.Cancelado)
        {
            return AplicarFiltros(MapearAutomaticasAVistaRow(context.CancelacionesAutomaticas), filtros, esUnion: true);
        }

        // Consolidado o null: unión de ambas tablas
        var qAutomaticas = AplicarFiltros(MapearAutomaticasAVistaRow(context.CancelacionesAutomaticas), filtros, esUnion: true);
        var qRetenidas = AplicarFiltros(MapearRetenidasAVistaRow(context.CancelacionesRetenidas), filtros, esUnion: true);
        return qAutomaticas.Union(qRetenidas);
    }

    /// <summary>
    /// Mapea sl_rp_cancelaciones_automaticas a CancelacionVistaRow (FECHA_VIGENCIA, ESTADO).
    /// </summary>
    private static IQueryable<CancelacionVistaRow> MapearAutomaticasAVistaRow(
        IQueryable<CancelacionAutomatica> source)
    {
        return source.Select(x => new CancelacionVistaRow
        {
            IdSponsor = x.IdSponsor,
            Sponsor = x.Sponsor,
            IdSucursal = x.IdSucursal,
            Sucursal = x.Sucursal,
            IdVendedor = x.IdVendedor,
            IdentificacionVendedor = x.IdentificacionVendedor,
            NombreVendedor = x.NombreVendedor,
            Ciudad = x.Ciudad,
            IdCliente = x.IdCliente,
            IdentificacionTitular = x.IdentificacionTitular,
            NombreTitular = x.NombreTitular,
            NumeroCertificado = x.NumeroCertificado,
            FechaVenta = x.FechaVenta,
            FechaVigencia = x.FechaVigencia,
            FechaRegistro = x.FechaRegistro,
            Estado = x.Estado,
            CuotasCobradas = x.CuotasCobradas,
            ResponsableCancelacion = x.EjecutivoCallCenter,
            MotivoCancelacion = x.MotivoCancelacion,
            Observaciones = x.ObservacionCancelacion,
            Canal = x.Canal,
            IdClientePlanProducto = x.IdClientePlanProducto,
            IdPlanProducto = x.IdPlan,
            CmpPlanProducto = x.Plan,
            IdProducto = x.IdProducto,
            CmpProducto = x.Producto,
            IdGrupoProducto = x.IdGrupoProducto,
            CmpNombreGrupoProducto = x.GrupoProducto,
            IdTipoCancelacion = x.IdTipoCancelacion,
            IdJson = x.IdJson,
            DescripcionJson = x.DescripcionJson
        });
    }

    /// <summary>
    /// Mapea sl_rp_cancelaciones_retenidas a CancelacionVistaRow (ESTADO; no se proyectan fechas de cobertura).
    /// </summary>
    private static IQueryable<CancelacionVistaRow> MapearRetenidasAVistaRow(
        IQueryable<CancelacionRetenida> source)
    {
        return source.Select(x => new CancelacionVistaRow
        {
            IdSponsor = x.IdSponsor,
            Sponsor = x.Sponsor,
            IdSucursal = x.IdSucursal,
            Sucursal = x.Sucursal,
            IdVendedor = x.IdVendedor,
            IdentificacionVendedor = x.IdentificacionVendedor,
            NombreVendedor = x.NombreVendedor,
            Ciudad = x.Ciudad,
            IdCliente = x.IdCliente,
            IdentificacionTitular = x.IdentificacionTitular,
            NombreTitular = x.NombreTitular,
            NumeroCertificado = x.NumeroCertificado,
            FechaVenta = x.FechaVenta,
            FechaVigencia = (DateTime?)null,
            FechaRegistro = x.FechaRegistro,
            Estado = x.Estado,
            CuotasCobradas = x.CuotasCobradas,
            ResponsableCancelacion = x.EjecutivoCallCenter,
            MotivoCancelacion = x.MotivoCancelacion,
            Observaciones = x.ObservacionCancelacion,
            Canal = x.Canal,
            IdClientePlanProducto = x.IdClientePlanProducto,
            IdPlanProducto = x.IdPlan,
            CmpPlanProducto = x.Plan,
            IdProducto = x.IdProducto,
            CmpProducto = x.Producto,
            IdGrupoProducto = x.IdGrupoProducto,
            CmpNombreGrupoProducto = x.GrupoProducto,
            IdTipoCancelacion = x.IdTipoCancelacion,
            IdJson = x.IdJson,
            DescripcionJson = x.DescripcionJson
        });
    }

    private static IQueryable<CancelacionVistaRow> AplicarFiltros(
        IQueryable<CancelacionVistaRow> query,
        CancelacionesFiltrosConsulta filtros,
        bool esUnion)
    {
        query = AplicarFiltroFechas(query, filtros.FechaDesde, filtros.FechaHastaExclusiva);
        query = AplicarFiltroGrupoProducto(query, filtros.IdsGrupoProducto);
        query = AplicarFiltroProducto(query, filtros.IdsProducto);
        query = AplicarFiltroPlan(query, filtros.IdsPlan);
        query = AplicarFiltroSponsor(query, filtros.IdsSponsor);
        query = AplicarFiltroVendedor(query, filtros.IdsVendedor);
        query = AplicarFiltroPatronesIdJson(query, filtros.PatronesIdJson);

        return query;
    }

    private static IQueryable<CancelacionVistaRow> AplicarFiltroGrupoProducto(
        IQueryable<CancelacionVistaRow> query,
        IReadOnlyList<short>? ids)
    {
        if (ids == null || ids.Count == 0)
            return query;

        return query.Where(x => x.IdGrupoProducto != null && ids.Contains(x.IdGrupoProducto.Value));
    }

    private static IQueryable<CancelacionVistaRow> AplicarFiltroProducto(
        IQueryable<CancelacionVistaRow> query,
        IReadOnlyList<int>? ids)
    {
        if (ids == null || ids.Count == 0)
            return query;

        return query.Where(x => x.IdProducto != null && ids.Contains(x.IdProducto.Value));
    }

    private static IQueryable<CancelacionVistaRow> AplicarFiltroPlan(
        IQueryable<CancelacionVistaRow> query,
        IReadOnlyList<int>? ids)
    {
        if (ids == null || ids.Count == 0)
            return query;

        return query.Where(x => x.IdPlanProducto != null && ids.Contains(x.IdPlanProducto.Value));
    }

    private static IQueryable<CancelacionVistaRow> AplicarFiltroSponsor(
        IQueryable<CancelacionVistaRow> query,
        IReadOnlyList<short>? ids)
    {
        if (ids == null || ids.Count == 0)
            return query;

        return query.Where(x => x.IdSponsor != null && ids.Contains(x.IdSponsor.Value));
    }

    private static IQueryable<CancelacionVistaRow> AplicarFiltroVendedor(
        IQueryable<CancelacionVistaRow> query,
        IReadOnlyList<short>? ids)
    {
        if (ids == null || ids.Count == 0)
            return query;

        return query.Where(x => x.IdVendedor != null && ids.Contains(x.IdVendedor.Value));
    }

    private static IQueryable<CancelacionVistaRow> AplicarFiltroPatronesIdJson(
        IQueryable<CancelacionVistaRow> query,
        IReadOnlyList<string>? patrones)
    {
        if (patrones == null || patrones.Count == 0)
            return query;

        return query.Where(x => x.IdJson != null && patrones.Any(p => EF.Functions.Like(x.IdJson, p)));
    }


    private static IQueryable<CancelacionVistaRow> AplicarFiltroFechas(
        IQueryable<CancelacionVistaRow> query,
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva)
    {
        query = query.Where(x => x.FechaRegistro != null && x.FechaRegistro < fechaHastaExclusiva);

        if (fechaDesde.HasValue)
            query = query.Where(x => x.FechaRegistro >= fechaDesde.Value);

        return query;
    }

}
