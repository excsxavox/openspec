using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un usuario por correo (usado por Autenticación)
/// </summary>
public class ObtenerPorCorreoCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILogger<ObtenerPorCorreoCasoDeUso> _logger;

    /// <summary>
    /// Constructor del caso de uso para obtener usuario por correo
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio para acceso a usuarios</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ObtenerPorCorreoCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILogger<ObtenerPorCorreoCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener un usuario por su correo electrónico
    /// </summary>
    /// <param name="solicitud">Solicitud con el correo del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con la información del usuario</returns>
    /// <exception cref="UsuarioNoEncontradoException">Si el usuario no existe</exception>
    /// <exception cref="ValidacionDominioException">Si el usuario está inactivo</exception>
    public async Task<UsuarioRespuesta> EjecutarAsync(
        ObtenerPorCorreoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        var correo = solicitud.Correo.Trim();

        var usuario = await _usuarioRepositorio.ObtenerPorCorreoAsync(
            correo, 
            cancellationToken);

        if (usuario == null)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Usuario no encontrado con correo: {Correo}", correo);
            }
            throw new UsuarioNoEncontradoException(correo);
        }

        if (!usuario.Activo)
        {
            var idUsuario = usuario.IdUsuario;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Usuario encontrado pero está inactivo: {IdUsuario}", idUsuario);
            }
            throw new ValidacionDominioException("El usuario no está activo");
        }

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            usuario.Correo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.NombreUsuario,
            usuario.Documento,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            IdPerfil: null, // No se obtiene perfil en este caso de uso (usado por autenticación)
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            ZonaJerarquia: null, // No se construye jerarquía en este caso de uso (usado por autenticación)
            Lugares: new List<LugarJerarquiaDto>(), // No se construyen lugares en este caso de uso
            usuario.TipoIdentificacion,
            usuario.CodigoIdentificacion,
            usuario.IdAffinity
        );
    }
}
