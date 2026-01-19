namespace SaludSa.Digitalizacion.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para almacenamiento de archivos
/// </summary>
public interface IServicioAlmacenamientoArchivos
{
    /// <summary>
    /// Guarda un archivo y devuelve la ruta de almacenamiento
    /// </summary>
    Task<string> GuardarArchivoAsync(
        Stream contenido,
        string nombreArchivo,
        string extension,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el contenido de un archivo
    /// </summary>
    Task<Stream> ObtenerArchivoAsync(
        string rutaArchivo,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina un archivo del almacenamiento
    /// </summary>
    Task EliminarArchivoAsync(
        string rutaArchivo,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene múltiples archivos para crear un ZIP
    /// </summary>
    Task<Stream> CrearZipAsync(
        List<(string rutaArchivo, string nombreArchivo)> archivos,
        CancellationToken cancellationToken = default);
}
