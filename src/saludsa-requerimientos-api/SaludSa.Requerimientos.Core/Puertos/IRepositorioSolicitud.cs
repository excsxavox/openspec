using SaludSa.Requerimientos.Core.Dominio.Entidades;

namespace SaludSa.Requerimientos.Core.Puertos;

/// <summary>
/// Puerto para operaciones de repositorio relacionadas con Solicitud
/// </summary>
public interface IRepositorioSolicitud
{
    /// <summary>
    /// Crea una nueva solicitud con sus teléfonos de contacto relacionados
    /// </summary>
    /// <param name="solicitud">Solicitud a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Solicitud creada</returns>
    Task<Solicitud> CrearAsync(
        Solicitud solicitud,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una solicitud por su ID incluyendo sus teléfonos de contacto
    /// </summary>
    /// <param name="idSolicitud">ID de la solicitud a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Solicitud con teléfonos relacionados, o null si no existe</returns>
    Task<Solicitud?> ObtenerPorIdAsync(
        Guid idSolicitud,
        CancellationToken cancellationToken = default);
}
