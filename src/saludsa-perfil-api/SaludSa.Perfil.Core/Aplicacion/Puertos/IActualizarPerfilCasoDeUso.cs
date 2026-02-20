using SaludSa.Perfil.Core.Aplicacion.Contratos;

namespace SaludSa.Perfil.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para actualizar perfiles.
/// </summary>
public interface IActualizarPerfilCasoDeUso
{
    /// <summary>
    /// Actualiza un perfil y sincroniza sus componentes.
    /// </summary>
    /// <param name="solicitud">Solicitud de actualizacion.</param>
    /// <param name="idCompaniaDelToken">Compania del token.</param>
    /// <param name="usuarioAuditoria">Usuario auditor de la operacion.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Perfil actualizado.</returns>
    Task<PerfilActualizadoDto> EjecutarAsync(
        ActualizarPerfilSolicitud solicitud,
        Guid? idCompaniaDelToken,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}
