using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener una zona por su IdAffinity
/// </summary>
public interface IObtenerZonaPorIdAffinityCasoDeUso
{
    /// <summary>
    /// Obtiene una zona por su IdAffinity
    /// </summary>
    /// <param name="idAffinity">IdAffinity de la zona</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle de la zona o null si no se encuentra</returns>
    Task<ZonaDetalleDto?> EjecutarAsync(int idAffinity, CancellationToken cancellationToken = default);
}
