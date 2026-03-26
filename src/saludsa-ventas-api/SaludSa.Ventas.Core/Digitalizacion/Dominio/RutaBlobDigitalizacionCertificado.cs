using SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Digitalizacion.Dominio;

/// <summary>
/// Interpreta rutas virtuales de certificados bajo la estructura de digitalización en Blob.
/// </summary>
public static class RutaBlobDigitalizacionCertificado
{
    /// <summary>
    /// Obtiene la ruta del blob relativa al contenedor desde una URL absoluta típica de Azure Blob.
    /// </summary>
    /// <param name="urlCompleta">URL del blob.</param>
    /// <returns>Ruta con segmentos separados por <c>/</c>, o null si no es una URL válida.</returns>
    public static string? ExtraerRutaBlobDesdeUrl(string urlCompleta)
    {
        if (!Uri.TryCreate(urlCompleta, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var segments = uri.Segments;
        if (segments.Length < 3)
        {
            return null;
        }

        var blobPath = string.Join("", segments.Skip(2));
        return Uri.UnescapeDataString(blobPath);
    }

    /// <summary>
    /// Indica si el blob está bajo ACTUALIZADOS o DESTINO (no bajo ELIMINADOS) y devuelve los parámetros para moverlo a ELIMINADOS.
    /// </summary>
    /// <param name="rutaBlob">Ruta completa dentro del contenedor.</param>
    /// <param name="nombreCarpetaRaiz">Segmentos antes de la carpeta ACTUALIZADOS/DESTINO.</param>
    /// <param name="carpetaOrigen">ACTUALIZADOS o DESTINO.</param>
    /// <param name="rutaRelativaBlob">Ruta del archivo relativa a esa carpeta.</param>
    /// <returns>True si aplica mover a ELIMINADOS vía API de digitalización.</returns>
    public static bool IntentarResolverMoverHaciaEliminados(
        string rutaBlob,
        out string nombreCarpetaRaiz,
        out string carpetaOrigen,
        out string rutaRelativaBlob)
    {
        nombreCarpetaRaiz = string.Empty;
        carpetaOrigen = string.Empty;
        rutaRelativaBlob = string.Empty;

        var segmentos = rutaBlob.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segmentos.Length < 3)
        {
            return false;
        }

        for (var i = 0; i < segmentos.Length - 1; i++)
        {
            if (string.Equals(
                    segmentos[i],
                    EstructuraBlobDigitalizacionConstantes.CARPETA_ELIMINADOS,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        var indiceCarpetaOrigen = -1;
        for (var i = 1; i < segmentos.Length; i++)
        {
            if (string.Equals(segmentos[i], EstructuraBlobDigitalizacionConstantes.CARPETA_DESTINO, StringComparison.OrdinalIgnoreCase))
            {
                indiceCarpetaOrigen = i;
                carpetaOrigen = EstructuraBlobDigitalizacionConstantes.CARPETA_DESTINO;
                break;
            }

            if (string.Equals(segmentos[i], EstructuraBlobDigitalizacionConstantes.CARPETA_ACTUALIZADOS, StringComparison.OrdinalIgnoreCase))
            {
                indiceCarpetaOrigen = i;
                carpetaOrigen = EstructuraBlobDigitalizacionConstantes.CARPETA_ACTUALIZADOS;
                break;
            }
        }

        if (indiceCarpetaOrigen < 1 || indiceCarpetaOrigen >= segmentos.Length - 1)
        {
            return false;
        }

        nombreCarpetaRaiz = string.Join("/", segmentos.Take(indiceCarpetaOrigen));
        rutaRelativaBlob = string.Join("/", segmentos.Skip(indiceCarpetaOrigen + 1));
        return !string.IsNullOrEmpty(nombreCarpetaRaiz) && !string.IsNullOrEmpty(rutaRelativaBlob);
    }
}
