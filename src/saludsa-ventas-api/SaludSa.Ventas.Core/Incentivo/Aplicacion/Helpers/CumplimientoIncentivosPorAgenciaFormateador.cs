using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Formatea el cumplimiento como porcentaje para la tabla de incentivos por agencia (regla de tres).
/// </summary>
public static class CumplimientoIncentivosPorAgenciaFormateador
{
    /// <summary>
    /// Regla de tres: porcentaje = (realizado / meta) × 100. Devuelve cultura es-ES (p. ej. <c>87,78%</c>) o <c>0,00%</c> si meta ≤ 0.
    /// </summary>
    /// <param name="realizado">Valor logrado en la misma unidad que la meta (ventas o puntos cobrados).</param>
    /// <param name="meta">Meta del período; debe ser &gt; 0 para un porcentaje distinto de cero.</param>
    public static string Formatear(decimal realizado, decimal meta)
    {
        if (meta <= 0)
        {
            return "0,00%";
        }

        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var porcentaje = realizado / meta * 100m;
        return porcentaje.ToString("N2", cultura) + "%";
    }

    /// <summary>
    /// Regla de tres respecto a <see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodo"/>:
    /// si <see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodoEsMetaEnPuntos"/> es <c>true</c> (flujo internacional en puntos),
    /// <c>realizado = PuntosCobradosPeriodo</c>; si no, <c>realizado = VentasPeriodo</c>. Porcentaje = <c>realizado / meta × 100</c>.
    /// </summary>
    public static string FormatearReglaDeTresParaFila(FilaTablaIncentivosPorAgenciaDto fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        var realizado = fila.MetaPeriodoEsMetaEnPuntos
            ? fila.PuntosCobradosPeriodo
            : fila.VentasPeriodo;
        return Formatear(realizado, fila.MetaPeriodo);
    }
}
