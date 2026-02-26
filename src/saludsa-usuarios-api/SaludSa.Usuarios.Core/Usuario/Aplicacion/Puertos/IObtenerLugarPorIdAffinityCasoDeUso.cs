using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener un lugar por su IdAffinity
/// </summary>
public interface IObtenerLugarPorIdAffinityCasoDeUso
{
    /// <summary>
    /// Obtiene un lugar por su IdAffinity
    /// </summary>
    /// <param name="idAffinity">IdAffinity del lugar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle del lugar o null si no se encuentra</returns>
    Task<LugarDetalleDto?> EjecutarAsync(int idAffinity, CancellationToken cancellationToken = default);
}
