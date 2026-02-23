using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener un lugar por su ID
/// </summary>
public interface IObtenerLugarPorIdCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener un lugar por su ID
    /// </summary>
    /// <param name="idLugar">ID del lugar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle completo del lugar</returns>
    Task<LugarDetalleDto> EjecutarAsync(Guid idLugar, CancellationToken cancellationToken = default);
}
