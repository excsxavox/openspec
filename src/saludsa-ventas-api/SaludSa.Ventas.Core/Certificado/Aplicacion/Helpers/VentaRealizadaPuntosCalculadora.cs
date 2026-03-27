using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Calcula las métricas de puntos «ventas realizadas» por fila de venta y un período <c>[inicio, finExclusivo)</c>,
/// alineado a CUB primera cuota y digitalización (misma línea que incentivos por agencia).
/// </summary>
public static class VentaRealizadaPuntosCalculadora
{
    /// <summary>
    /// Calcula los cinco rubros de puntos para una venta en el período indicado.
    /// </summary>
    /// <param name="venta">Venta (activa, completada, con contrato Affinity y fecha de venta esperados en el llamador para resultados no triviales).</param>
    /// <param name="periodoInicio">Inicio inclusive del período (p. ej. primer día del mes).</param>
    /// <param name="periodoFinExclusivo">Fin exclusivo del período.</param>
    /// <param name="puntosVentaNueva">Mapa IdPlan → puntos venta nueva desde parametrización.</param>
    /// <param name="puntosUpgrade">Mapa IdPlan → puntos upgrade.</param>
    /// <param name="metaPuntosNivel1Respaldo">Respaldo si el plan no está en mapas.</param>
    /// <param name="cub">Lectura CUB para el contrato; null si no hay filas.</param>
    /// <param name="ventaTieneDocumentoDigitalizado">Si la venta tiene al menos un documento con código de digitalización.</param>
    /// <returns>Cinco métricas; puede ser todo cero si la venta no aplica.</returns>
    public static VentaRealizadaPuntosDto Calcular(
        Venta venta,
        DateTime periodoInicio,
        DateTime periodoFinExclusivo,
        IReadOnlyDictionary<int, decimal> puntosVentaNueva,
        IReadOnlyDictionary<int, decimal> puntosUpgrade,
        decimal? metaPuntosNivel1Respaldo,
        PrimeraCuotaPorContratoAffinityLectura? cub,
        bool ventaTieneDocumentoDigitalizado)
    {
        ArgumentNullException.ThrowIfNull(venta);
        ArgumentNullException.ThrowIfNull(puntosVentaNueva);
        ArgumentNullException.ThrowIfNull(puntosUpgrade);

        if (!venta.Activo
            || !VentaConsultaHelper.EsEstadoCompletado(venta.IdCatEstado)
            || !venta.IdContratoAffinity.HasValue
            || venta.IdContratoAffinity.Value <= 0
            || !venta.FechaVenta.HasValue)
        {
            return new VentaRealizadaPuntosDto(0, 0, 0, 0, 0);
        }

        var puntosUnitarios = ObtenerPuntosUnitariosPlan(
            venta,
            puntosVentaNueva,
            puntosUpgrade,
            metaPuntosNivel1Respaldo);
        var fv = venta.FechaVenta.Value;
        var ventaEnPeriodo = fv >= periodoInicio && fv < periodoFinExclusivo;
        var ventaAntesPeriodo = fv < periodoInicio;

        var enUniversoCub = cub != null && (cub.ExisteFilaPrincipal || cub.ExisteFilaInt);
        var tienePagoRegistrado = cub != null
            && (cub.MaxCmpFechaPagadaPrincipal.HasValue || cub.ExisteFilaInt);
        var fechaPago = ObtenerFechaPagoPrimeraCuotaEfectiva(cub);

        var pagoEnPeriodo = fechaPago.HasValue
            && fechaPago.Value >= periodoInicio
            && fechaPago.Value < periodoFinExclusivo;

        decimal pv = 0, pnc = 0, pc = 0, pcma = 0;

        if (ventaAntesPeriodo && tienePagoRegistrado && pagoEnPeriodo)
        {
            pcma = puntosUnitarios;
        }
        else if (ventaEnPeriodo && tienePagoRegistrado && pagoEnPeriodo)
        {
            pc = puntosUnitarios;
        }
        else if (ventaEnPeriodo && enUniversoCub && tienePagoRegistrado && !pagoEnPeriodo)
        {
            pv = puntosUnitarios;
        }
        else if (ventaEnPeriodo && !tienePagoRegistrado)
        {
            pnc = puntosUnitarios;
        }

        var hayMetricaPerimetro = pv + pnc + pc + pcma > 0;
        var pnd = hayMetricaPerimetro && !ventaTieneDocumentoDigitalizado ? puntosUnitarios : 0;

        return new VentaRealizadaPuntosDto(pv, pnc, pc, pcma, pnd);
    }

    /// <summary>
    /// Obtiene la fecha efectiva de primera cuota (máximo entre tablas principal e INT).
    /// </summary>
    public static DateTime? ObtenerFechaPagoPrimeraCuotaEfectiva(PrimeraCuotaPorContratoAffinityLectura? cub)
    {
        if (cub == null)
        {
            return null;
        }

        DateTime? max = null;
        if (cub.MaxCmpFechaPagadaPrincipal.HasValue)
        {
            max = cub.MaxCmpFechaPagadaPrincipal.Value;
        }

        if (cub.ExisteFilaInt && cub.MaxCmpFechaPagadaInt.HasValue)
        {
            max = max.HasValue
                ? (max.Value >= cub.MaxCmpFechaPagadaInt.Value ? max : cub.MaxCmpFechaPagadaInt)
                : cub.MaxCmpFechaPagadaInt;
        }

        return max;
    }

    /// <summary>
    /// Puntos unitarios según plan y si la venta es upgrade.
    /// </summary>
    public static decimal ObtenerPuntosUnitariosPlan(
        Venta venta,
        IReadOnlyDictionary<int, decimal> puntosVentaNueva,
        IReadOnlyDictionary<int, decimal> puntosUpgrade,
        decimal? metaPuntosNivel1Respaldo)
    {
        var esUpgrade = venta.IdVentasPadre.HasValue && venta.IdVentasPadre.Value != Guid.Empty;
        var defectoNueva = metaPuntosNivel1Respaldo ?? 1m;
        var defectoUpgrade = metaPuntosNivel1Respaldo ?? defectoNueva;
        if (esUpgrade)
        {
            return puntosUpgrade.TryGetValue(venta.IdPlan, out var pu) ? pu : defectoUpgrade;
        }

        return puntosVentaNueva.TryGetValue(venta.IdPlan, out var pv) ? pv : defectoNueva;
    }
}
