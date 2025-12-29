using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un usuario existente según el prompt
/// </summary>
public class ActualizarUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioHash _servicioHash;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly ILogger<ActualizarUsuarioCasoDeUso> _logger;

    public ActualizarUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioHash servicioHash,
        IServicioPerfilUsuario servicioPerfilUsuario,
        ILogger<ActualizarUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioHash = servicioHash;
        _servicioPerfilUsuario = servicioPerfilUsuario;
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

        // Validar formato de correo si cambió
        if (!string.IsNullOrWhiteSpace(solicitud.Correo) && solicitud.Correo != usuario.Correo)
        {
            if (!ValidarFormatoCorreo(solicitud.Correo))
            {
                throw new ValidacionDominioExcepcion("El formato del correo electrónico no es válido");
            }

            // Validar unicidad del correo
            var hashCorreo = _servicioHash.GenerarSha256(solicitud.Correo.ToLowerInvariant().Trim());
            if (await _usuarioRepositorio.ExistePorHashCorreoAsync(hashCorreo, cancellationToken))
            {
                throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con el correo {solicitud.Correo}");
            }

            usuario.ActualizarCorreo(solicitud.Correo, hashCorreo, "sistema");
        }

        // Validar unicidad de identificación si cambió
        if (!string.IsNullOrWhiteSpace(solicitud.Identificacion) && solicitud.Identificacion != usuario.Documento)
        {
            if (await _usuarioRepositorio.ExistePorIdentificacionAsync(solicitud.Identificacion, cancellationToken))
            {
                throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con la identificación {solicitud.Identificacion}");
            }
        }

        // Validar que el perfil exista y esté activo (vía gRPC)
        var perfilActivo = await _servicioPerfilUsuario.VerificarPerfilActivoAsync(solicitud.IdPerfil, cancellationToken);
        if (!perfilActivo)
        {
            throw new EntidadNoEncontradaExcepcion("Perfil", solicitud.IdPerfil);
        }

        // Actualizar usuario
        usuario.Actualizar(solicitud.Nombres, solicitud.Apellidos, usuario.IdCompania, "sistema");

        // Actualizar estado
        if (solicitud.Estado != usuario.Activo)
        {
            if (solicitud.Estado)
            {
                usuario.Activar("sistema");
            }
            else
            {
                usuario.Desactivar("sistema");
            }
        }

        // Persistir cambios
        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation("Usuario actualizado exitosamente: {IdUsuario}", usuario.IdUsuario);

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            usuario.Correo,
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

    private bool ValidarFormatoCorreo(string correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
            return false;

        try
        {
            var regex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase);
            return regex.IsMatch(correo);
        }
        catch
        {
            return false;
        }
    }
}
