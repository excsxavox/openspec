using System.Collections.Generic;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Construye entidades usadas por <see cref="VentaRealizadaPuntosCalculadora"/> a partir de filas
/// <see cref="VentaConPrimeraCuotaCubPorRangoLectura"/> (venta + CUB en un solo join).
/// </summary>
public static class VentaPrimeraCuotaCubPorRangoMapeoHelper
{
    /// <summary>
    /// Arma una <see cref="Venta"/> mínima con los campos que consume el calculador de puntos realizados.
    /// </summary>
    /// <param name="fila">Fila de <see cref="VentasPrimeraCuotaCubPorMesLectura.Filas"/> (join ventas + CUB agrupado por mes en el repositorio).</param>
    /// <param name="planesPorIdPlan">
    /// Opcional; si la venta no trae <c>IdProducto</c> / <c>IdGrupoProducto</c> y existe el plan en catálogo Affinity,
    /// completa esos ids para que los mapas por producto/grupo (p. ej. <c>ProductoPuntos_*</c>) coincidan con la parametrización.
    /// </param>
    /// <returns>Instancia solo para cálculo; no representa una carga completa desde persistencia.</returns>
    public static Venta CrearVentaParaCalculoPuntos(
        VentaConPrimeraCuotaCubPorRangoLectura fila,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan = null)
    {
        ArgumentNullException.ThrowIfNull(fila);
        var venta = new Venta
        {
            IdVentas = fila.IdVentas,
            IdCatEstado = fila.IdCatEstado,
            IdContratoAffinity = fila.IdContratoAffinity,
            FechaVenta = fila.FechaVenta,
            IdVentasPadre = fila.IdVentasPadre,
            IdPlan = fila.IdPlan,
            IdProducto = fila.IdProducto,
            IdGrupoProducto = fila.IdGrupoProducto,
            IdLugar = fila.IdLugar,
            IdVendedor = fila.IdVendedor
        };

        CompletarIdsProductoGrupoDesdeCatalogoPlanSiFaltanEnVenta(venta, planesPorIdPlan);
        return venta;
    }

    /// <summary>
    /// Copia <c>ProductoId</c> y <c>GrupoProductoId</c> del plan Affinity cuando la venta no los tiene, para alinear con mapas de puntos por producto/grupo.
    /// </summary>
    private static void CompletarIdsProductoGrupoDesdeCatalogoPlanSiFaltanEnVenta(
        Venta venta,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan)
    {
        if (planesPorIdPlan == null || planesPorIdPlan.Count == 0 || venta.IdPlan <= 0)
        {
            return;
        }

        if (!planesPorIdPlan.TryGetValue(venta.IdPlan, out var plan))
        {
            return;
        }

        if (venta.IdProducto <= 0 && plan.ProductoId > 0)
        {
            venta.IdProducto = plan.ProductoId;
        }

        if (venta.IdGrupoProducto <= 0
            && plan.GrupoProductoId.HasValue
            && plan.GrupoProductoId.Value > 0)
        {
            venta.IdGrupoProducto = plan.GrupoProductoId.Value;
        }
    }

    /// <summary>
    /// Convierte la porción CUB de la fila en la lectura agregada esperada por <see cref="VentaRealizadaPuntosCalculadora"/>.
    /// </summary>
    /// <param name="fila">Fila con join a <c>TEMP_HIS_CUB_PRIMER_CUOTA</c>.</param>
    /// <returns>Lectura con fila principal presente y fecha máxima la de esa fila (tabla con clave por contrato).</returns>
    public static PrimeraCuotaPorContratoAffinityLectura CrearLecturaCubDesdeFilaJoin(
        VentaConPrimeraCuotaCubPorRangoLectura fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        return new PrimeraCuotaPorContratoAffinityLectura(
            fila.IdContratoAffinity,
            ExisteFilaPrincipal: true,
            MaxCmpFechaPagadaPrincipal: fila.CmpFechaPagada,
            ExisteFilaInt: false,
            MaxCmpFechaPagadaInt: null);
    }
}
