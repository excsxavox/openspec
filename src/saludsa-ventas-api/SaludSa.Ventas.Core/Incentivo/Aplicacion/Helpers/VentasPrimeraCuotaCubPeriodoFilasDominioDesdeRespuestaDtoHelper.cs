using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Convierte la precarga CUB serializada en DTO de consulta por agencia al modelo de dominio usado por
/// <see cref="VentaRealizadaPuntosCalculadora"/> (p. ej. desglose «mis ventas» por agrupación).
/// </summary>
public static class VentasPrimeraCuotaCubPeriodoFilasDominioDesdeRespuestaDtoHelper
{
    /// <summary>
    /// Mapea mes a mes conservando filas merge venta+CUB.
    /// </summary>
    public static List<VentasPrimeraCuotaCubPorMesLectura> MapearLista(
        IReadOnlyList<VentasPrimeraCuotaCubMesRespuestaDto>? meses)
    {
        if (meses == null || meses.Count == 0)
        {
            return new List<VentasPrimeraCuotaCubPorMesLectura>();
        }

        var salida = new List<VentasPrimeraCuotaCubPorMesLectura>(meses.Count);
        foreach (var mes in meses)
        {
            salida.Add(MapearMes(mes));
        }

        return salida;
    }

    private static VentasPrimeraCuotaCubPorMesLectura MapearMes(VentasPrimeraCuotaCubMesRespuestaDto mes)
    {
        ArgumentNullException.ThrowIfNull(mes);
        var filasDominio = new List<VentaConPrimeraCuotaCubPorRangoLectura>(mes.Filas.Count);
        foreach (var f in mes.Filas)
        {
            filasDominio.Add(MapearFila(f));
        }

        var ejecutivos = filasDominio.Select(x => x.IdVendedor).Distinct().Count();
        return new VentasPrimeraCuotaCubPorMesLectura(
            mes.PrimerDiaMesCalendario,
            filasDominio,
            filasDominio.Count,
            ejecutivos);
    }

    private static VentaConPrimeraCuotaCubPorRangoLectura MapearFila(VentaConPrimeraCuotaCubPeriodoFilaRespuestaDto f)
    {
        ArgumentNullException.ThrowIfNull(f);
        return new VentaConPrimeraCuotaCubPorRangoLectura(
            f.IdVentas,
            f.IdCompania,
            f.IdLugar,
            f.IdContratoAffinity,
            f.FechaVenta,
            f.IdPlan,
            f.IdProducto,
            f.IdVendedor,
            f.IdCatEstado,
            f.IdVentasPadre,
            f.IdClientePlanProducto,
            f.CmpFechaPagada,
            f.IdEstadoDePago,
            f.IdGrupoProducto);
    }
}
