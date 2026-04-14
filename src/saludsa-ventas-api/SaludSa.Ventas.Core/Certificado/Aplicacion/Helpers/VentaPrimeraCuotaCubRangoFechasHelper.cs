namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Normaliza rangos de fechas para consultas que filtran por <see cref="SaludSa.Ventas.Core.Certificado.Entidades.Venta.FechaVenta"/> en combinación con <c>TEMP_HIS_CUB_PRIMER_CUOTA</c>.
/// </summary>
public static class VentaPrimeraCuotaCubRangoFechasHelper
{
    /// <summary>
    /// Obtiene el último día del mismo mes calendario que <paramref name="fechaReferencia"/> (23:59:59 no se aplica; solo fecha).
    /// </summary>
    /// <param name="fechaReferencia">Cualquier día del mes (p. ej. primer día del mes de consulta).</param>
    /// <returns>Fecha del último día de ese mes a medianoche.</returns>
    public static DateTime ObtenerUltimoDiaMesCalendarioInclusive(DateTime fechaReferencia)
    {
        var primer = new DateTime(
            fechaReferencia.Year,
            fechaReferencia.Month,
            1,
            0,
            0,
            0,
            fechaReferencia.Kind);
        return primer.AddMonths(1).AddDays(-1);
    }

    /// <summary>
    /// Convierte un rango calendario inclusivo en <c>[inicio, fin)</c> para comparar contra <c>datetime</c> en base de datos.
    /// </summary>
    /// <param name="fechaVentaDesde">Primer día inclusivo (se usa solo la parte fecha).</param>
    /// <param name="fechaVentaHastaInclusive">Último día inclusivo (se usa solo la parte fecha).</param>
    /// <returns>Inicio inclusivo a medianoche y fin exclusivo (día siguiente a <paramref name="fechaVentaHastaInclusive"/>).</returns>
    public static (DateTime InicioInclusivo, DateTime FinExclusivo) NormalizarRangoPorFechaVentaInclusive(
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive)
    {
        var inicio = fechaVentaDesde.Date;
        var finExclusivo = fechaVentaHastaInclusive.Date.AddDays(1);
        return (inicio, finExclusivo);
    }
}
