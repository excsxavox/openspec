namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Resultado de la exportación de un reporte.
/// Permite al controlador mapear a IActionResult (File, BadRequest, InternalServerError).
/// </summary>
/// <param name="ArchivoBytes">Bytes del archivo exportado (null si hubo error)</param>
/// <param name="NombreArchivo">Nombre del archivo generado</param>
/// <param name="CantidadRegistros">Cantidad de registros exportados</param>
/// <param name="ErrorMensaje">Mensaje de error si la operación falló</param>
/// <param name="EsErrorValidacion">True si es error de validación (400), false si es error de servidor (500)</param>
public record ExportacionReporteResultado(
    byte[]? ArchivoBytes,
    string? NombreArchivo,
    int? CantidadRegistros,
    string? ErrorMensaje,
    bool EsErrorValidacion = false)
{
    /// <summary>
    /// Indica si la exportación fue exitosa.
    /// </summary>
    public bool EsExitoso => ArchivoBytes != null && NombreArchivo != null && ErrorMensaje == null;

    /// <summary>
    /// Crea un resultado exitoso.
    /// </summary>
    public static ExportacionReporteResultado Exitoso(byte[] archivoBytes, string nombreArchivo, int cantidadRegistros) =>
        new(archivoBytes, nombreArchivo, cantidadRegistros, null, false);

    /// <summary>
    /// Crea un resultado de error de validación (400).
    /// </summary>
    public static ExportacionReporteResultado ErrorValidacion(string mensaje) =>
        new(null, null, null, mensaje, true);

    /// <summary>
    /// Crea un resultado de error de servidor (500).
    /// </summary>
    public static ExportacionReporteResultado Error(string mensaje) =>
        new(null, null, null, mensaje, false);
}
