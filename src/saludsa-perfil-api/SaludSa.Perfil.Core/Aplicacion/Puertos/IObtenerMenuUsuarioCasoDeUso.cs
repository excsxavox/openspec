using SaludSa.Perfil.Core.Aplicacion.Contratos;

namespace SaludSa.Perfil.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener el menu del usuario autenticado.
/// </summary>
public interface IObtenerMenuUsuarioCasoDeUso
{
    /// <summary>
    /// Obtiene el menu del usuario segun su perfil activo.
    /// </summary>
    /// <param name="idUsuario">Identificador del usuario autenticado.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Menu construido para el usuario.</returns>
    Task<MenuUsuarioRespuesta> EjecutarAsync(Guid idUsuario, CancellationToken cancellationToken = default);
}
