using SaludSa.Perfil.Core.Aplicacion.Contratos;

namespace SaludSa.Perfil.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener el detalle completo de un perfil.
/// </summary>
public interface IObtenerPerfilPorIdCasoDeUso
{
    /// <summary>
    /// Obtiene un perfil por su identificador.
    /// </summary>
    /// <param name="idPerfil">Identificador del perfil.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Detalle completo del perfil.</returns>
    Task<PerfilDetalleCompletoDto> EjecutarAsync(Guid idPerfil, CancellationToken cancellationToken = default);
}
