using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Constantes;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio;

/// <summary>
/// Utilidades para nombres de carpeta raíz de la estructura de digitalización en Blob Storage.
/// </summary>
public static class EstructuraCarpetasDigitalizacionUtilidades
{
    /// <summary>
    /// Sanitiza el nombre de carpeta raíz de la misma forma que al crear la estructura virtual.
    /// </summary>
    /// <param name="nombre">Nombre enviado por el cliente.</param>
    /// <returns>Nombre recortado y sin caracteres prohibidos en rutas de blob.</returns>
    public static string SanitizarNombreCarpetaRaiz(string nombre)
    {
        var recortado = nombre.Trim();
        var caracteresInvalidos = new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        foreach (var caracter in caracteresInvalidos)
        {
            recortado = recortado.Replace(caracter, '_');
        }

        recortado = recortado.Trim();
        if (recortado.Length > EstructuraCarpetasDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ)
        {
            recortado = recortado[..EstructuraCarpetasDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ];
        }

        return recortado;
    }
}
