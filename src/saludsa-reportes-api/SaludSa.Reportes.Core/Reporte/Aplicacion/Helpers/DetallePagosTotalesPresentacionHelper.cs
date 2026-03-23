using System.Globalization;
using Reportes.Aplicacion.DTOs;

namespace Reportes.Aplicacion.Helpers;

/// <summary>
/// Formato de presentación para totales del reporte Detalle de Pagos (API JSON, cultura es-EC).
/// </summary>
public static class DetallePagosTotalesPresentacionHelper
{
    private const string CulturaPresentacionCodigo = "es-EC";

    private static readonly CultureInfo CulturaPresentacion =
        CultureInfo.GetCultureInfo(CulturaPresentacionCodigo);

    /// <summary>
    /// Formatea cantidades enteras con separador de miles (cultura es-EC).
    /// </summary>
    public static string FormatearCantidad(int valor) =>
        valor.ToString("N0", CulturaPresentacion);

    /// <summary>
    /// Formatea montos con dos decimales y separador de miles (cultura es-EC).
    /// </summary>
    public static string FormatearMonto(decimal valor) =>
        valor.ToString("N2", CulturaPresentacion);

    /// <summary>
    /// Construye el DTO de respuesta API con los mismos nombres de propiedad que los agregados numéricos, en formato texto.
    /// </summary>
    /// <param name="agregados">Totales calculados en repositorio.</param>
    /// <returns>DTO listo para serializar en JSON.</returns>
    public static ReporteDetallePagosTotalesDto MapearAgregadosAPresentacion(
        ReporteDetallePagosTotalesAgregadosDto agregados)
    {
        ArgumentNullException.ThrowIfNull(agregados);

        return new ReporteDetallePagosTotalesDto
        {
            TotalRegistros = FormatearCantidad(agregados.TotalRegistros),
            TotalCobrosPeriodoCantidad = FormatearCantidad(agregados.TotalCobrosPeriodoCantidad),
            TotalCobrosPeriodoValor = FormatearMonto(agregados.TotalCobrosPeriodoValor),
            TotalCobrosCuentasCantidad = FormatearCantidad(agregados.TotalCobrosCuentasCantidad),
            TotalCobrosCuentasValor = FormatearMonto(agregados.TotalCobrosCuentasValor),
            TotalCobrosTarjetasCantidad = FormatearCantidad(agregados.TotalCobrosTarjetasCantidad),
            TotalCobrosTarjetasValor = FormatearMonto(agregados.TotalCobrosTarjetasValor),
            TotalImpuestosCantidad = FormatearCantidad(agregados.TotalImpuestosCantidad),
            TotalImpuestosValor = FormatearMonto(agregados.TotalImpuestosValor),
            PrimaTotalTarjetasValor = FormatearMonto(agregados.PrimaTotalTarjetasValor),
            TotalDevolucionesCantidad = FormatearCantidad(agregados.TotalDevolucionesCantidad),
            TotalDevolucionesValor = FormatearMonto(agregados.TotalDevolucionesValor)
        };
    }
}
