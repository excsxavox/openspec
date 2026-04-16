using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Interpreta <see cref="IncentivosMisVentasCobrosAgrupacionLineaCalculoDto.Codigo"/> para el detalle paginado.
/// </summary>
public static class IncentivosMisVentasCobrosAgrupacionCodigoLineaParserHelper
{
    /// <summary>
    /// Intenta extraer el identificador del parámetro de agrupación y si el detalle es «mes actual» o «meses anteriores».
    /// </summary>
    /// <param name="codigoLinea">Código de línea (p. ej. <c>COBROS_AGRUP_…_MES_ACTUAL</c>).</param>
    /// <param name="idParametroAgrupacion">GUID del registro de parametrización.</param>
    /// <param name="detalleEsMesActual"><c>true</c> si el sufijo es mes actual; <c>false</c> si es meses anteriores.</param>
    /// <returns><c>true</c> si el formato es válido.</returns>
    public static bool IntentarParsear(
        string? codigoLinea,
        out Guid idParametroAgrupacion,
        out bool detalleEsMesActual)
    {
        idParametroAgrupacion = Guid.Empty;
        detalleEsMesActual = false;
        if (string.IsNullOrWhiteSpace(codigoLinea))
        {
            return false;
        }

        var codigo = codigoLinea.Trim();
        var prefijo = IncentivosMisVentasCobrosAgrupacionCodigosConstantes.PrefijoCodigoLineaCobrosAgrupacion;
        if (!codigo.StartsWith(prefijo, StringComparison.Ordinal))
        {
            return false;
        }

        var resto = codigo.Substring(prefijo.Length);
        string guidTexto;
        if (resto.EndsWith(
                IncentivosMisVentasCobrosAgrupacionCodigosConstantes.SufijoCodigoLineaMesActual,
                StringComparison.Ordinal))
        {
            detalleEsMesActual = true;
            guidTexto = resto.Substring(
                0,
                resto.Length - IncentivosMisVentasCobrosAgrupacionCodigosConstantes.SufijoCodigoLineaMesActual.Length);
        }
        else if (resto.EndsWith(
                     IncentivosMisVentasCobrosAgrupacionCodigosConstantes.SufijoCodigoLineaMesesAnteriores,
                     StringComparison.Ordinal))
        {
            detalleEsMesActual = false;
            guidTexto = resto.Substring(
                0,
                resto.Length - IncentivosMisVentasCobrosAgrupacionCodigosConstantes.SufijoCodigoLineaMesesAnteriores.Length);
        }
        else
        {
            return false;
        }

        return Guid.TryParseExact(guidTexto, "N", out idParametroAgrupacion)
               && idParametroAgrupacion != Guid.Empty;
    }
}
