using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener usuarios por jerarquía
/// </summary>
public interface IObtenerUsuariosPorJerarquiaCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener usuarios por jerarquía
    /// </summary>
    /// <param name="idUsuarioAutenticado">ID del usuario autenticado</param>
    /// <param name="solicitud">Solicitud con filtros de jerarquía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios que cumplen la jerarquía</returns>
    Task<List<UsuarioJerarquiaRespuesta>> EjecutarAsync(
        Guid idUsuarioAutenticado,
        ObtenerUsuariosPorJerarquiaSolicitud solicitud,
        CancellationToken cancellationToken = default);
}
