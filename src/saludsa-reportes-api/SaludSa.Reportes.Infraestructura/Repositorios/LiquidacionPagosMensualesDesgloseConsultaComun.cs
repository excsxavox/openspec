using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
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
