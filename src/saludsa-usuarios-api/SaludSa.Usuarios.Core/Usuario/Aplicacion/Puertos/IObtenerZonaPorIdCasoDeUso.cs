using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener una zona por su ID
/// </summary>
public interface IObtenerZonaPorIdCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener una zona por su ID
    /// </summary>
    /// <param name="idZona">ID de la zona</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle completo de la zona</returns>
    Task<ZonaDetalleDto> EjecutarAsync(Guid idZona, CancellationToken cancellationToken = default);
}
