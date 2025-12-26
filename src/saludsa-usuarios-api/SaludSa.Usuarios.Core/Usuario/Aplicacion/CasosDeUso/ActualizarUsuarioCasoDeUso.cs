using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un usuario existente
/// </summary>
public class ActualizarUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ICompaniaRepositorio _companiaRepositorio;
    private readonly ILogger<ActualizarUsuarioCasoDeUso> _logger;

    public ActualizarUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ICompaniaRepositorio companiaRepositorio,
        ILogger<ActualizarUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _companiaRepositorio = companiaRepositorio;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        ActualizarUsuarioSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Actualizando usuario con ID: {IdUsuario}", solicitud.IdUsuario);

        // Obtener usuario existente
        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(solicitud.IdUsuario, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(solicitud.IdUsuario);
        }

        // Validar que la compañía existe
        var compania = await _companiaRepositorio.ObtenerPorIdAsync(solicitud.IdCompania, cancellationToken);
        if (compania == null)
        {
            throw new EntidadNoEncontradaExcepcion("Compañía", solicitud.IdCompania);
        }

        // Actualizar usuario
        usuario.Actualizar(solicitud.Nombre, solicitud.Apellido, solicitud.IdCompania);

        // Persistir cambios
        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation("Usuario actualizado exitosamente: {IdUsuario}", usuario.IdUsuario);

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            string.Empty, // No retornamos el correo en actualización
            usuario.HashCorreo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion
        );
    }
}
