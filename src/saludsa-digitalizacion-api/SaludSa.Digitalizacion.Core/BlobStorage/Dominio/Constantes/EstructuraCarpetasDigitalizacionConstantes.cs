namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Constantes;

/// <summary>
/// Nombres fijos de subcarpetas virtuales y marcador para la estructura de digitalización en Blob Storage.
/// </summary>
public static class EstructuraCarpetasDigitalizacionConstantes
{
    /// <summary>
    /// Contenedor usado por defecto cuando el cliente gRPC no envía contenedor.
    /// </summary>
    public const string CONTENEDOR_POR_DEFECTO = "certificados";

    /// <summary>
    /// Subcarpeta para documentos actualizados.
    /// </summary>
    public const string CARPETA_ACTUALIZADOS = "ACTUALIZADOS";

    /// <summary>
    /// Subcarpeta de destino principal.
    /// </summary>
    public const string CARPETA_DESTINO = "DESTINO";

    /// <summary>
    /// Subcarpeta para elementos eliminados.
    /// </summary>
    public const string CARPETA_ELIMINADOS = "ELIMINADOS";

    /// <summary>
    /// Blob marcador de tamaño cero que materializa la carpeta virtual.
    /// </summary>
    public const string NOMBRE_MARCADOR_ESTRUCTURA = ".estructura";

    /// <summary>
    /// Tipo MIME del marcador.
    /// </summary>
    public const string TIPO_CONTENIDO_MARCADOR = "application/octet-stream";

    /// <summary>
    /// Longitud máxima del segmento de carpeta raíz tras sanitizar.
    /// </summary>
    public const int LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ = 200;
}
