using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto (interfaz) para el caso de uso de obtener usuarios por lugares
/// </summary>
public interface IObtenerUsuariosPorLugaresCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener usuarios por lugares
    /// Retorna todos los usuarios que tengan alguno de los lugares especificados configurado
    /// </summary>
    /// <param name="idUsuarioAutenticado">ID del usuario autenticado</param>
    /// <param name="solicitud">Solicitud con idCompania e idLugares</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios que tienen alguno de los lugares especificados</returns>
    Task<List<UsuarioJerarquiaRespuesta>> EjecutarAsync(
        Guid idUsuarioAutenticado,
        ObtenerUsuariosPorLugaresSolicitud solicitud,
        CancellationToken cancellationToken = default);
}
