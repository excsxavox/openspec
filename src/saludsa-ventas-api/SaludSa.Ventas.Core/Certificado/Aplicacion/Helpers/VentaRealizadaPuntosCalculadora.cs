using System.Collections.Generic;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Intervalo half-open <c>[Inicio, FinExclusivo)</c> para el cálculo de puntos de ventas realizadas.
/// </summary>
/// <param name="Inicio">Inicio inclusive del período (p. ej. primer día del mes).</param>
/// <param name="FinExclusivo">Fin exclusivo del período.</param>
public readonly record struct PeriodoVentasRealizadas(DateTime Inicio, DateTime FinExclusivo);

/// <summary>
/// Parámetros de contexto para <see cref="VentaRealizadaPuntosCalculadora.Calcular(Venta, VentaRealizadaPuntosCalculoParametros)"/>:
/// período, mapas de puntos, CUB y digitalización.
/// </summary>
/// <param name="Periodo">Rango <c>[Inicio, FinExclusivo)</c> del mes o ventana analizada.</param>
/// <param name="PuntosVentaNueva">Mapa IdPlan → puntos venta nueva desde parametrización.</param>
/// <param name="PuntosUpgrade">Mapa IdPlan → puntos upgrade.</param>
/// <param name="MetaPuntosNivel1Respaldo">Respaldo si el plan no está en mapas.</param>
/// <param name="Cub">Lectura CUB para el contrato; null si no hay filas.</param>
/// <param name="VentaTieneDocumentoDigitalizado">Si la venta tiene al menos un documento con código de digitalización.</param>
/// <param name="PuntosVentaNuevaPorGrupoProducto">Opcional; puntos por <c>IdGrupoProducto</c>.</param>
/// <param name="PuntosUpgradePorGrupoProducto">Opcional; upgrade por <c>IdGrupoProducto</c>.</param>
public sealed record VentaRealizadaPuntosCalculoParametros(
    PeriodoVentasRealizadas Periodo,
    IReadOnlyDictionary<int, decimal> PuntosVentaNueva,
    IReadOnlyDictionary<int, decimal> PuntosUpgrade,
    decimal? MetaPuntosNivel1Respaldo,
    PrimeraCuotaPorContratoAffinityLectura? Cub,
    bool VentaTieneDocumentoDigitalizado,
    IReadOnlyDictionary<int, decimal>? PuntosVentaNuevaPorGrupoProducto = null,
    IReadOnlyDictionary<int, decimal>? PuntosUpgradePorGrupoProducto = null);

/// <summary>
/// Calcula las métricas de puntos «ventas realizadas» por fila de venta y un período <c>[inicio, finExclusivo)</c>,
/// alineado a CUB primera cuota y digitalización (misma línea que incentivos por agencia).
/// </summary>
public static class VentaRealizadaPuntosCalculadora
{
    private static readonly IReadOnlyDictionary<int, decimal> MapaPuntosPorClaveVacio =
        new Dictionary<int, decimal>();

    /// <summary>
    /// Banderas derivadas de fecha de venta, período y CUB para clasificar el rubro de puntos.
    /// </summary>
    private readonly record struct IndicadoresRubrosVentaRealizada(
        bool VentaAntesPeriodo,
        bool VentaEnPeriodo,
        bool EnUniversoCub,
        bool TienePagoRegistrado,
        bool PagoEnPeriodo);

    /// <summary>
    /// Calcula los cinco rubros de puntos para una venta en el período y contexto indicados en <paramref name="parametros"/>.
    /// </summary>
    /// <param name="venta">Venta (activa, completada, con contrato Affinity y fecha de venta esperados en el llamador para resultados no triviales).</param>
    /// <param name="parametros">Período, mapas de puntos, CUB y bandera de digitalización.</param>
    /// <returns>Cinco métricas; pueden ser únicamente ceros si la venta no aplica.</returns>
    public static VentaRealizadaPuntosDto Calcular(Venta venta, VentaRealizadaPuntosCalculoParametros parametros)
    {
        ArgumentNullException.ThrowIfNull(venta);
        ArgumentNullException.ThrowIfNull(parametros);
        ArgumentNullException.ThrowIfNull(parametros.PuntosVentaNueva);
        ArgumentNullException.ThrowIfNull(parametros.PuntosUpgrade);

        if (EsVentaExcluidaDelCalculoDePuntos(venta))
        {
            return new VentaRealizadaPuntosDto(0, 0, 0, 0, 0);
        }

        var puntosUnitarios = ObtenerPuntosUnitariosPlan(
            venta,
            parametros.PuntosVentaNueva,
            parametros.PuntosUpgrade,
            parametros.MetaPuntosNivel1Respaldo,
            parametros.PuntosVentaNuevaPorGrupoProducto,
            parametros.PuntosUpgradePorGrupoProducto);
        var indicadores = CrearIndicadoresRubrosVentaRealizada(venta, parametros.Periodo, parametros.Cub);
        var (pv, pnc, pc, pcma) = CalcularRubrosPerimetro(indicadores, puntosUnitarios);

        var hayMetricaPerimetro = pv + pnc + pc + pcma > 0;
        var pnd = hayMetricaPerimetro && !parametros.VentaTieneDocumentoDigitalizado ? puntosUnitarios : 0;

        return new VentaRealizadaPuntosDto(pv, pnc, pc, pcma, pnd);
    }

    /// <summary>
    /// Indica si la venta no debe generar métricas (inactiva, estado no completado, sin Affinity o sin fecha).
    /// </summary>
    private static bool EsVentaExcluidaDelCalculoDePuntos(Venta venta)
    {
        return !venta.Activo
            || !VentaConsultaHelper.EsEstadoCompletado(venta.IdCatEstado)
            || !venta.IdContratoAffinity.HasValue
            || venta.IdContratoAffinity.Value <= 0
            || !venta.FechaVenta.HasValue;
    }

    /// <summary>
    /// Construye banderas a partir de la fecha de venta, el período y la lectura CUB.
    /// </summary>
    private static IndicadoresRubrosVentaRealizada CrearIndicadoresRubrosVentaRealizada(
        Venta venta,
        PeriodoVentasRealizadas periodo,
        PrimeraCuotaPorContratoAffinityLectura? cub)
    {
        var fv = venta.FechaVenta!.Value;
        var ventaEnPeriodo = fv >= periodo.Inicio && fv < periodo.FinExclusivo;
        var ventaAntesPeriodo = fv < periodo.Inicio;
        var enUniversoCub = cub != null && (cub.ExisteFilaPrincipal || cub.ExisteFilaInt);
        var tienePagoRegistrado = cub != null
            && (cub.MaxCmpFechaPagadaPrincipal.HasValue || cub.ExisteFilaInt);
        var fechaPago = ObtenerFechaPagoPrimeraCuotaEfectiva(cub);
        var pagoEnPeriodo = fechaPago.HasValue
            && fechaPago.Value >= periodo.Inicio
            && fechaPago.Value < periodo.FinExclusivo;
        return new IndicadoresRubrosVentaRealizada(
            ventaAntesPeriodo,
            ventaEnPeriodo,
            enUniversoCub,
            tienePagoRegistrado,
            pagoEnPeriodo);
    }

    /// <summary>
    /// Asigna puntos vendidos, no cobrados, cobrados en mes o cobrados en meses anteriores según reglas de período y CUB.
    /// </summary>
    private static (decimal Pv, decimal Pnc, decimal Pc, decimal Pcma) CalcularRubrosPerimetro(
        IndicadoresRubrosVentaRealizada indicadores,
        decimal puntosUnitarios)
    {
        if (indicadores.VentaAntesPeriodo && indicadores.TienePagoRegistrado && indicadores.PagoEnPeriodo)
        {
            return (0, 0, 0, puntosUnitarios);
        }

        if (indicadores.VentaEnPeriodo && indicadores.TienePagoRegistrado && indicadores.PagoEnPeriodo)
        {
            return (0, 0, puntosUnitarios, 0);
        }

        if (indicadores.VentaEnPeriodo && indicadores.EnUniversoCub && indicadores.TienePagoRegistrado && !indicadores.PagoEnPeriodo)
        {
            return (puntosUnitarios, 0, 0, 0);
        }

        if (indicadores.VentaEnPeriodo && !indicadores.TienePagoRegistrado)
        {
            return (0, puntosUnitarios, 0, 0);
        }

        return (0, 0, 0, 0);
    }

    /// <summary>
    /// Obtiene la fecha efectiva de primera cuota desde <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> (la tabla INT ya no existe).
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
            var fechaInt = cub.MaxCmpFechaPagadaInt.Value;
            if (!max.HasValue || max.Value < fechaInt)
            {
                max = fechaInt;
            }
        }

        return max;
    }

    /// <summary>
    /// Puntos unitarios según plan (y respaldo por grupo de producto) y si la venta es upgrade.
    /// </summary>
    /// <param name="puntosVentaNuevaPorGrupoProducto">Opcional; si no hay entrada por <c>IdPlan</c> se usa <c>IdGrupoProducto</c>.</param>
    /// <param name="puntosUpgradePorGrupoProducto">Opcional; análogo para upgrade.</param>
    public static decimal ObtenerPuntosUnitariosPlan(
        Venta venta,
        IReadOnlyDictionary<int, decimal> puntosVentaNueva,
        IReadOnlyDictionary<int, decimal> puntosUpgrade,
        decimal? metaPuntosNivel1Respaldo,
        IReadOnlyDictionary<int, decimal>? puntosVentaNuevaPorGrupoProducto = null,
        IReadOnlyDictionary<int, decimal>? puntosUpgradePorGrupoProducto = null)
    {
        var esUpgrade = venta.IdVentasPadre.HasValue && venta.IdVentasPadre.Value != Guid.Empty;
        var defectoNueva = metaPuntosNivel1Respaldo ?? 1m;
        var defectoUpgrade = metaPuntosNivel1Respaldo ?? defectoNueva;
        var porGrupoNueva = puntosVentaNuevaPorGrupoProducto ?? MapaPuntosPorClaveVacio;
        var porGrupoUp = puntosUpgradePorGrupoProducto ?? MapaPuntosPorClaveVacio;
        if (esUpgrade)
        {
            if (puntosUpgrade.TryGetValue(venta.IdPlan, out var pu))
            {
                return pu;
            }

            return porGrupoUp.TryGetValue(venta.IdGrupoProducto, out var pug)
                ? pug
                : defectoUpgrade;
        }

        if (puntosVentaNueva.TryGetValue(venta.IdPlan, out var pv))
        {
            return pv;
        }

        return porGrupoNueva.TryGetValue(venta.IdGrupoProducto, out var pvg)
            ? pvg
            : defectoNueva;
    }
}
