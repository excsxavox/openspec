using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Mapea lecturas de dominio ventas + CUB a DTOs de respuesta de API.
/// </summary>
public static class VentasPrimeraCuotaCubPeriodoRespuestaMapeoHelper
{
    /// <summary>
    /// Convierte la lista agrupada por mes en DTOs de respuesta; si <paramref name="agrupadasPorMes"/> es null devuelve lista vacía.
    /// </summary>
    /// <param name="agrupadasPorMes">Salida de <see cref="SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IVentasPeriodoServicio.ObtenerVentasPrimeraCuotaCubAgrupadasPorMesAsync"/>.</param>
    /// <returns>Lista ordenada igual que la entrada.</returns>
    public static List<VentasPrimeraCuotaCubMesRespuestaDto> MapearLista(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes)
    {
        if (agrupadasPorMes == null || agrupadasPorMes.Count == 0)
        {
            return new List<VentasPrimeraCuotaCubMesRespuestaDto>();
        }

        var resultado = new List<VentasPrimeraCuotaCubMesRespuestaDto>(agrupadasPorMes.Count);
        foreach (var mes in agrupadasPorMes)
        {
            resultado.Add(MapearMes(mes));
        }

        return resultado;
    }

    private static VentasPrimeraCuotaCubMesRespuestaDto MapearMes(VentasPrimeraCuotaCubPorMesLectura mes)
    {
        var filasDto = new List<VentaConPrimeraCuotaCubPeriodoFilaRespuestaDto>(mes.Filas.Count);
        foreach (var fila in mes.Filas)
        {
            filasDto.Add(MapearFila(fila));
        }

        return new VentasPrimeraCuotaCubMesRespuestaDto
        {
            PrimerDiaMesCalendario = mes.PrimerDiaMesCalendario,
            Cantidad = mes.Cantidad,
            Filas = filasDto
        };
    }

    private static VentaConPrimeraCuotaCubPeriodoFilaRespuestaDto MapearFila(VentaConPrimeraCuotaCubPorRangoLectura fila)
    {
        return new VentaConPrimeraCuotaCubPeriodoFilaRespuestaDto
        {
            IdVentas = fila.IdVentas,
            IdCompania = fila.IdCompania,
            IdLugar = fila.IdLugar,
            IdContratoAffinity = fila.IdContratoAffinity,
            FechaVenta = fila.FechaVenta,
            IdPlan = fila.IdPlan,
            IdProducto = fila.IdProducto,
            IdGrupoProducto = fila.IdGrupoProducto,
            IdVendedor = fila.IdVendedor,
            IdCatEstado = fila.IdCatEstado,
            IdVentasPadre = fila.IdVentasPadre,
            IdClientePlanProducto = fila.IdClientePlanProducto,
            CmpFechaPagada = fila.CmpFechaPagada,
            IdEstadoDePago = fila.IdEstadoDePago
        };
    }

    /// <summary>
    /// Mapea conteos por zona a DTO de respuesta.
    /// </summary>
    public static List<VentasPrimeraCuotaCubDistribucionPorZonaRespuestaDto> MapearDistribucionPorZona(
        IReadOnlyList<VentasPrimeraCuotaCubPorZonaConteoLectura>? conteos)
    {
        if (conteos == null || conteos.Count == 0)
        {
            return new List<VentasPrimeraCuotaCubDistribucionPorZonaRespuestaDto>();
        }

        var lista = new List<VentasPrimeraCuotaCubDistribucionPorZonaRespuestaDto>(conteos.Count);
        foreach (var c in conteos)
        {
            lista.Add(new VentasPrimeraCuotaCubDistribucionPorZonaRespuestaDto
            {
                IdZona = c.IdZona,
                NombreZona = c.NombreZona,
                Cantidad = c.Cantidad
            });
        }

        return lista;
    }
}
