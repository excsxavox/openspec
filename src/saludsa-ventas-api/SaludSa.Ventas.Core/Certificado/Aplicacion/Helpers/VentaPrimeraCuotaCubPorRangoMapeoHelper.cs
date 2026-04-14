using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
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
    /// <returns>Instancia solo para cálculo; no representa una carga completa desde persistencia.</returns>
    public static Venta CrearVentaParaCalculoPuntos(VentaConPrimeraCuotaCubPorRangoLectura fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        return new Venta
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
