using SaludSa.Perfil.Core.Aplicacion.Contratos;

namespace SaludSa.Perfil.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para cambiar el estado de un perfil.
/// </summary>
public interface ICambiarEstadoPerfilCasoDeUso
{
    /// <summary>
    /// Cambia el estado de un perfil.
    /// </summary>
    /// <param name="idPerfil">Identificador del perfil.</param>
    /// <param name="activo">Nuevo estado activo.</param>
    /// <param name="usuarioAuditoria">Usuario auditor de la operacion.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Perfil con estado actualizado.</returns>
    Task<PerfilEstadoCambiadoDto> EjecutarAsync(
        Guid idPerfil,
        bool activo,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}
