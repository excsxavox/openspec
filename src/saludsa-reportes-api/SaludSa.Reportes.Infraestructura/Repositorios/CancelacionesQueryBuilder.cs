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
    private const string EstadoRetenido = "RETENIDO";

    /// <summary>
    /// Construye IQueryable de CancelacionVistaRow con los filtros aplicados.
    /// </summary>
    public static IQueryable<CancelacionVistaRow> ConstruirQuery(
        ReportesDbContext context,
        CancelacionesFiltrosConsulta filtros)
    {
        IQueryable<CancelacionVistaRow> query;

        if (filtros.TipoCancelacion == 1)
        {
            query = AplicarFiltros(
                context.CancelacionesAutomaticas.Select(x => new CancelacionVistaRow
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
                    FechaCoberturaDesde = x.FechaCoberturaDesde,
                    FechaCoberturaHasta = x.FechaCoberturaHasta,
                    FechaRegistro = x.FechaRegistro,
                    Estado = x.Amostrar,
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
                }),
                filtros,
                esUnion: false);
        }
        else if (filtros.TipoCancelacion == 2)
        {
            query = AplicarFiltros(
                context.CancelacionesRetenidas.Select(x => new CancelacionVistaRow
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
                    FechaCoberturaDesde = x.FechaCoberturaDesde,
                    FechaCoberturaHasta = x.FechaCoberturaHasta,
                    FechaRegistro = x.FechaRegistro,
                    Estado = x.Amostrar,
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
                }),
                filtros,
                esUnion: false);
        }
        else
        {
            var qAutomaticas = context.CancelacionesAutomaticas.Select(x => new CancelacionVistaRow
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
                FechaCoberturaDesde = x.FechaCoberturaDesde,
                FechaCoberturaHasta = x.FechaCoberturaHasta,
                FechaRegistro = x.FechaRegistro,
                Estado = x.Amostrar,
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
            var qRetenidas = context.CancelacionesRetenidas.Select(x => new CancelacionVistaRow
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
                FechaCoberturaDesde = x.FechaCoberturaDesde,
                FechaCoberturaHasta = x.FechaCoberturaHasta,
                FechaRegistro = x.FechaRegistro,
                Estado = x.Amostrar,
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

            var qAutomaticasFiltrada = AplicarFiltros(qAutomaticas, filtros, esUnion: true);
            var qRetenidasFiltrada = AplicarFiltros(qRetenidas, filtros, esUnion: true);

            query = qAutomaticasFiltrada.Union(qRetenidasFiltrada);
            query = AplicarFiltroTipoReporte(query, filtros.TipoReporte);
        }

        return query.OrderByDescending(x => x.FechaRegistro);
    }

    private static IQueryable<CancelacionVistaRow> AplicarFiltros(
        IQueryable<CancelacionVistaRow> query,
        CancelacionesFiltrosConsulta filtros,
        bool esUnion)
    {
        query = AplicarFiltroFechas(query, filtros.FechaDesde, filtros.FechaHastaExclusiva);

        if (filtros.IdsGrupoProducto != null && filtros.IdsGrupoProducto.Count > 0)
            query = query.Where(x => x.IdGrupoProducto != null && filtros.IdsGrupoProducto.Contains(x.IdGrupoProducto.Value));

        if (filtros.IdsProducto != null && filtros.IdsProducto.Count > 0)
            query = query.Where(x => x.IdProducto != null && filtros.IdsProducto.Contains(x.IdProducto.Value));

        if (filtros.IdsPlan != null && filtros.IdsPlan.Count > 0)
            query = query.Where(x => x.IdPlanProducto != null && filtros.IdsPlan.Contains(x.IdPlanProducto.Value));

        if (filtros.IdsSponsor != null && filtros.IdsSponsor.Count > 0)
            query = query.Where(x => x.IdSponsor != null && filtros.IdsSponsor.Contains(x.IdSponsor.Value));

        if (filtros.IdsVendedor != null && filtros.IdsVendedor.Count > 0)
            query = query.Where(x => x.IdVendedor != null && filtros.IdsVendedor.Contains(x.IdVendedor.Value));

        if (filtros.PatronesIdJson != null && filtros.PatronesIdJson.Count > 0)
        {
            var patrones = filtros.PatronesIdJson;
            query = query.Where(x => x.IdJson != null && patrones.Any(p => EF.Functions.Like(x.IdJson, p)));
        }

        if (!esUnion)
            query = AplicarFiltroTipoReporte(query, filtros.TipoReporte);

        return query;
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

    private static IQueryable<CancelacionVistaRow> AplicarFiltroTipoReporte(
        IQueryable<CancelacionVistaRow> query,
        TipoReporteCancelaciones? tipoReporte)
    {
        if (!tipoReporte.HasValue || tipoReporte.Value == TipoReporteCancelaciones.Consolidado)
            return query;

        return tipoReporte.Value switch
        {
            TipoReporteCancelaciones.Retenido => query.Where(x =>
                x.Estado != null && EF.Functions.Like(x.Estado, EstadoRetenido)),
            TipoReporteCancelaciones.Cancelado => query.Where(x =>
                x.Estado == null || !EF.Functions.Like(x.Estado, EstadoRetenido)),
            _ => query
        };
    }

    private static CancelacionVistaRow ProjectAutomaticaAVista(CancelacionAutomatica x)
    {
        return new CancelacionVistaRow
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
            FechaCoberturaDesde = x.FechaCoberturaDesde,
            FechaCoberturaHasta = x.FechaCoberturaHasta,
            FechaRegistro = x.FechaRegistro,
            Estado = x.Amostrar,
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
        };
    }

    private static CancelacionVistaRow ProjectRetenidaAVista(CancelacionRetenida x)
    {
        return new CancelacionVistaRow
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
            FechaCoberturaDesde = x.FechaCoberturaDesde,
            FechaCoberturaHasta = x.FechaCoberturaHasta,
            FechaRegistro = x.FechaRegistro,
            Estado = x.Amostrar,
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
        };
    }
}
