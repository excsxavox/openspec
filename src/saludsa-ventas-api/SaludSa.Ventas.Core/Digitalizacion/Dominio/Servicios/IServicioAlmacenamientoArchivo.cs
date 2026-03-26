namespace SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

/// <summary>
/// Servicio para almacenar archivos en el repositorio externo
/// </summary>
public interface IServicioAlmacenamientoArchivo
{
    /// <summary>
    /// Almacena un archivo en el repositorio externo
    /// </summary>
    Task<(bool Exito, string NombreArchivoRepositorio, string RutaArchivo, string? MensajeError)> AlmacenarArchivoAsync(
        Stream archivo,
        string nombreArchivoOriginal,
        Guid idCertificado,
        long idSponsor,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la ruta base donde se almacenan los archivos
    /// </summary>
    string ObtenerRutaBase(long idSponsor);
}

