namespace SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;

/// <summary>
/// Nombres fijos de las subcarpetas de digitalización en Blob Storage (prefijo virtual común bajo la carpeta raíz indicada por el cliente).
/// </summary>
public static class EstructuraBlobDigitalizacionConstantes
{
    /// <summary>
    /// Prefijo de la carpeta raíz en Blob cuando el tenant no tiene <c>NombreCarpetaBlob</c> y se aprovisiona al generar certificado (seguido del nombre del sponsor sanitizado).
    /// </summary>
    public const string PREFIJO_NOMBRE_CARPETA_RAIZ_DIGITALIZACION = "Digitalizacion_";

    /// <summary>
    /// Subcarpeta para documentos actualizados.
    /// </summary>
    public const string CARPETA_ACTUALIZADOS = "ACTUALIZADOS";

    /// <summary>
    /// Subcarpeta de destino principal.
    /// </summary>
    public const string CARPETA_DESTINO = "DESTINO";

    /// <summary>
    /// Subcarpeta para elementos eliminados o movidos a eliminados.
    /// </summary>
    public const string CARPETA_ELIMINADOS = "ELIMINADOS";

    /// <summary>
    /// Nombre del blob marcador (cero bytes) que materializa la carpeta virtual en el explorador de blobs.
    /// </summary>
    public const string NOMBRE_MARCADOR_ESTRUCTURA = ".estructura";

    /// <summary>
    /// Longitud máxima permitida para el segmento de carpeta raíz tras sanitizar.
    /// </summary>
    public const int LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ = 200;
}
