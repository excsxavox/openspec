using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto (interfaz) para el caso de uso de obtener usuarios por perfil y lugares
/// </summary>
public interface IObtenerUsuariosPorPerfilYLugaresCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener usuarios por perfil y lugares
    /// Retorna todos los usuarios que tengan el perfil especificado Y pertenezcan a alguno de los lugares especificados
    /// </summary>
    /// <param name="idUsuarioAutenticado">ID del usuario autenticado</param>
    /// <param name="solicitud">Solicitud con idCompania, idPerfil e idLugares</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios que tienen el perfil especificado y pertenecen a alguno de los lugares especificados</returns>
    Task<List<UsuarioJerarquiaRespuesta>> EjecutarAsync(
        Guid idUsuarioAutenticado,
        ObtenerUsuariosPorPerfilYLugaresSolicitud solicitud,
        CancellationToken cancellationToken = default);
}
