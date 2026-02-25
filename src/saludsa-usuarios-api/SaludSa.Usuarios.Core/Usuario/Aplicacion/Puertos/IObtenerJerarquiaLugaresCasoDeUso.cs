using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener la jerarquía de lugares
/// </summary>
public interface IObtenerJerarquiaLugaresCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener la jerarquía de lugares de un tenant.
    /// Si se proporciona idUsuario, solo se devuelven los lugares asignados al usuario (UsuarioLugar) y sus hijos.
    /// </summary>
    /// <param name="idCompania">ID del tenant (IdTenant de CompaniaNegocio)</param>
    /// <param name="idUsuario">Opcional: ID del usuario; si tiene valor, se filtra a solo sus lugares y sus hijos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con la jerarquía de lugares</returns>
    Task<JerarquiaLugaresRespuesta> EjecutarAsync(Guid idCompania, Guid? idUsuario = null, CancellationToken cancellationToken = default);
}
