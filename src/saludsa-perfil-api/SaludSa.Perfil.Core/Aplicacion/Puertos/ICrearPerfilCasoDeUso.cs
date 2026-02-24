using SaludSa.Perfil.Core.Aplicacion.Contratos;

namespace SaludSa.Perfil.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear perfiles.
/// </summary>
public interface ICrearPerfilCasoDeUso
{
    /// <summary>
    /// Crea un perfil con sus componentes asociados.
    /// </summary>
    /// <param name="solicitud">Solicitud de creacion.</param>
    /// <param name="idCompaniaDelToken">Compania obtenida del token.</param>
    /// <param name="usuarioAuditoria">Usuario auditor de la operacion.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Perfil creado.</returns>
    Task<PerfilCreadoDto> EjecutarAsync(
        CrearPerfilSolicitud solicitud,
        Guid? idCompaniaDelToken,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}
