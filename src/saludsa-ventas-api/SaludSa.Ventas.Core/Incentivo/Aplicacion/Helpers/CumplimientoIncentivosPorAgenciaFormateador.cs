using System.Globalization;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Formatea el cumplimiento (ventas / meta) como porcentaje para la tabla de incentivos por agencia.
/// </summary>
public static class CumplimientoIncentivosPorAgenciaFormateador
{
    /// <summary>
    /// Devuelve el porcentaje con cultura es-ES (p. ej. <c>87,78%</c>) o <c>0,00%</c> si la meta no es positiva.
    /// </summary>
    public static string Formatear(decimal ventas, decimal meta)
    {
        if (meta <= 0)
        {
            return "0,00%";
        }

        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var porcentaje = ventas / meta * 100m;
        return porcentaje.ToString("N2", cultura) + "%";
    }
}
