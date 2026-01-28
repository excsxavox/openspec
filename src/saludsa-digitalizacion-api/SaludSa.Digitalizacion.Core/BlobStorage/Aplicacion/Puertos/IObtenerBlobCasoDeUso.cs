using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener un blob
/// </summary>
public interface IObtenerBlobCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener un blob
    /// </summary>
    /// <param name="contenedor">Nombre del contenedor</param>
    /// <param name="nombreBlob">Nombre del blob</param>
    /// <param name="nombreConexion">Nombre del secreto en Key Vault que contiene la cadena de conexión (opcional, si es null usa la conexión por defecto)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con el blob obtenido</returns>
    Task<Resultado<ObtenerBlobDto>> EjecutarAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);
}
